# -*- coding: utf-8 -*-
"""
锚点记事本 - Preview Rail 版

运行：
python anchor_notepad_preview.py

核心效果：
1. 正文单独一行写：=-= Redis
2. 左侧默认只显示短横线：
   -
   -
   -
3. 鼠标靠近左侧栏：
   - 当前横线变长、变黑
   - 上下相邻横线跟随轻微放大
   - 右侧弹出预览卡片，显示锚点标题和内容摘要
4. 点击横线跳转到对应正文位置
5. 本地 JSON 自动保存
"""

import ctypes
import json
import re
import sys
import time
import uuid
from pathlib import Path
import tkinter as tk
from tkinter import filedialog, messagebox, simpledialog
from tkinter import font as tkfont


def enable_high_dpi_awareness():
    """
    Windows 高 DPI 适配。
    解决 Tkinter 在 125% / 150% 缩放下窗口和字体发糊的问题。
    必须在创建 Tk 窗口之前调用。
    """
    if sys.platform != "win32":
        return

    try:
        # Windows 8.1+：Per-monitor DPI aware
        ctypes.windll.shcore.SetProcessDpiAwareness(2)
    except Exception:
        try:
            # 旧版 Windows fallback
            ctypes.windll.user32.SetProcessDPIAware()
        except Exception:
            pass


APP_NAME = "Zc-Text"
MARKER_PATTERN = re.compile(r"^\s*=-=\s*(.*?)\s*$")

# 所有可见面板、按钮、输入框、菜单和卡片统一使用这一套 R 角。
UI_RADIUS = 18


def rounded_polygon_points(x1, y1, x2, y2, radius):
    radius = max(0, min(radius, (x2 - x1) / 2, (y2 - y1) / 2))
    return [
        x1 + radius, y1,
        x2 - radius, y1,
        x2, y1,
        x2, y1 + radius,
        x2, y2 - radius,
        x2, y2,
        x2 - radius, y2,
        x1 + radius, y2,
        x1, y2,
        x1, y2 - radius,
        x1, y1 + radius,
        x1, y1,
    ]


class RoundedPanel(tk.Frame):
    """带统一圆角背景和内容区域的容器。"""

    def __init__(
        self,
        parent,
        *,
        fill,
        outline,
        radius=UI_RADIUS,
        border_width=1,
        inset=3,
        outer_bg=None,
        **kwargs,
    ):
        if outer_bg is None:
            try:
                outer_bg = parent.cget("bg")
            except Exception:
                outer_bg = fill

        super().__init__(
            parent,
            bg=outer_bg,
            bd=0,
            highlightthickness=0,
            **kwargs,
        )

        self._fill = fill
        self._outline = outline
        self._radius = radius
        self._border_width = border_width
        self._inset = inset

        self._canvas = tk.Canvas(
            self,
            bg=outer_bg,
            bd=0,
            highlightthickness=0,
        )
        self._canvas.place(relx=0, rely=0, relwidth=1, relheight=1)

        self.content = tk.Frame(
            self,
            bg=fill,
            bd=0,
            highlightthickness=0,
        )
        # 使用 pack 保留子控件的尺寸传递，顶部栏不会因为圆角背景而被压扁。
        self.content.pack(
            fill=tk.BOTH,
            expand=True,
            padx=inset,
            pady=inset,
        )

        # Canvas 创建在前、content 创建在后，内容区天然位于背景画布上方。
        # 不能调用 self._canvas.lower()：Canvas.lower 是 tag_lower，
        # 空参数会触发 TclError。
        self.bind("<Configure>", self._redraw, add="+")
        self.after_idle(self._redraw)

    def _redraw(self, event=None):
        width = max(2, self.winfo_width())
        height = max(2, self.winfo_height())

        self._canvas.delete("rounded_bg")
        points = rounded_polygon_points(
            self._border_width,
            self._border_width,
            width - self._border_width,
            height - self._border_width,
            self._radius,
        )
        self._canvas.create_polygon(
            points,
            smooth=True,
            splinesteps=24,
            fill=self._fill,
            outline=self._outline,
            width=self._border_width,
            tags="rounded_bg",
        )
        self._canvas.lower("rounded_bg")

    def set_fill(self, fill):
        self._fill = fill
        self.content.configure(bg=fill)
        self._redraw()


class RoundedButton(tk.Canvas):
    """统一 R 角的自绘按钮。"""

    def __init__(
        self,
        parent,
        *,
        text,
        command,
        font,
        fill="#ffffff",
        active_fill="#eef4fb",
        foreground="#454a52",
        outline="#dce4ee",
        radius=UI_RADIUS,
        padx=16,
        pady=10,
        min_width=0,
    ):
        self._font = font
        self._text = text
        self._command = command
        self._fill = fill
        self._active_fill = active_fill
        self._foreground = foreground
        self._outline = outline
        self._radius = radius
        self._padx = padx
        self._pady = pady
        self._min_width = min_width

        try:
            outer_bg = parent.cget("bg")
        except Exception:
            outer_bg = fill

        width, height = self._measure()
        super().__init__(
            parent,
            width=width,
            height=height,
            bg=outer_bg,
            bd=0,
            highlightthickness=0,
            cursor="hand2",
        )

        self.bind("<Enter>", lambda _e: self._draw(self._active_fill))
        self.bind("<Leave>", lambda _e: self._draw(self._fill))
        self.bind("<Button-1>", self._click)
        self.bind("<Configure>", lambda _e: self._draw(self._fill), add="+")
        self._draw(self._fill)

    def _measure(self):
        text_width = self._font.measure(self._text)
        line_height = self._font.metrics("linespace")
        width = max(self._min_width, text_width + self._padx * 2)
        height = line_height + self._pady * 2
        return int(width), int(height)

    def _draw(self, fill):
        width = max(2, self.winfo_width())
        height = max(2, self.winfo_height())
        self.delete("all")

        points = rounded_polygon_points(
            1,
            1,
            width - 1,
            height - 1,
            min(self._radius, height / 2),
        )
        self.create_polygon(
            points,
            smooth=True,
            splinesteps=24,
            fill=fill,
            outline=self._outline,
            width=1,
        )
        self.create_text(
            width / 2,
            height / 2,
            text=self._text,
            font=self._font,
            fill=self._foreground,
        )

    def _click(self, _event=None):
        if callable(self._command):
            self._command()
        return "break"

    def configure(self, cnf=None, **kwargs):
        if cnf:
            kwargs.update(cnf)

        redraw = False
        if "text" in kwargs:
            self._text = kwargs.pop("text")
            redraw = True
        if "command" in kwargs:
            self._command = kwargs.pop("command")
        if "state" in kwargs:
            # 当前软件只使用普通状态；保留参数兼容。
            kwargs.pop("state")

        if kwargs:
            tk.Canvas.configure(self, **kwargs)

        if redraw:
            width, height = self._measure()
            tk.Canvas.configure(self, width=width, height=height)
            self._draw(self._fill)

    config = configure


# -------------------- Windows Acrylic --------------------

def try_enable_windows_acrylic(root, opacity=0xD4):
    """Windows 10/11 尝试开启窗口级 Acrylic 模糊。"""
    if sys.platform != "win32":
        return False

    try:
        hwnd = root.winfo_id()

        class ACCENTPOLICY(ctypes.Structure):
            _fields_ = [
                ("AccentState", ctypes.c_int),
                ("AccentFlags", ctypes.c_int),
                ("GradientColor", ctypes.c_int),
                ("AnimationId", ctypes.c_int),
            ]

        class WINDOWCOMPOSITIONATTRIBDATA(ctypes.Structure):
            _fields_ = [
                ("Attribute", ctypes.c_int),
                ("Data", ctypes.c_void_p),
                ("SizeOfData", ctypes.c_size_t),
            ]

        ACCENT_ENABLE_ACRYLICBLURBEHIND = 4
        WCA_ACCENT_POLICY = 19

        accent = ACCENTPOLICY()
        accent.AccentState = ACCENT_ENABLE_ACRYLICBLURBEHIND
        accent.AccentFlags = 2
        # ABGR：AA BB GG RR，白色毛玻璃 tint
        accent.GradientColor = (opacity << 24) | (0xF6 << 16) | (0xFA << 8) | 0xFF
        accent.AnimationId = 0

        data = WINDOWCOMPOSITIONATTRIBDATA()
        data.Attribute = WCA_ACCENT_POLICY
        data.SizeOfData = ctypes.sizeof(accent)
        data.Data = ctypes.cast(ctypes.pointer(accent), ctypes.c_void_p)

        ctypes.windll.user32.SetWindowCompositionAttribute(hwnd, ctypes.byref(data))
        return True
    except Exception:
        return False


# -------------------- Data --------------------

def get_data_file() -> Path:
    app_dir = Path.home() / ".anchor_notepad"
    app_dir.mkdir(parents=True, exist_ok=True)
    return app_dir / "notes_preview_v7.json"


def now_ms() -> int:
    return int(time.time() * 1000)


def make_note(title="未命名笔记", content=""):
    return {
        "id": str(uuid.uuid4()),
        "title": title,
        "content": content,
        "formats": {
            "bold": [],
            "strike": [],
        },
        "created_at": now_ms(),
        "updated_at": now_ms(),
    }


def default_state():
    content = (
        "=-= Redis\n"
        "Redis 是内存数据库，常用于缓存、排行榜、分布式锁、消息队列等场景。\n"
        "这里可以记录 Redis 命令、持久化、主从复制和集群相关内容。\n\n"
        "=-= Docker\n"
        "Docker 用来打包应用运行环境。可以把 Python 服务、依赖包、模型文件一起放进镜像。\n"
        "这里可以记录 Dockerfile、docker compose、镜像构建和部署流程。\n\n"
        "=-= K8s\n"
        "Kubernetes 用来做容器编排，核心对象包括 Pod、Deployment、Service、Ingress 等。\n"
        "这里可以记录 kubeadm、Helm、Harbor、containerd 相关知识。\n\n"
        "=-= BERT\n"
        "BERT 是基于 Transformer Encoder 的预训练语言模型，常用于文本分类、问答、序列标注等 NLP 任务。\n"
        "这里可以记录 tokenizer、input_ids、attention_mask、pooler_output、量化和部署。\n\n"
        "普通内容不会生成左侧锚点。\n"
        "只有单独一行以 =-= 开头，才会生成左侧短横线和预览卡片。\n"
    )
    note = make_note("示例笔记", content)
    return {"current_id": note["id"], "notes": [note]}


# -------------------- App --------------------

class AnchorNotepadPreview(tk.Tk):
    def __init__(self):
        super().__init__()

        self.title(APP_NAME)
        self.geometry("2280x1520")
        self.minsize(880, 580)

        # 设置窗口图标
        try:
            # 兼容打包后的路径：优先使用 sys._MEIPASS（pyinstaller 临时目录）
            if getattr(sys, '_MEIPASS', None):
                icon_path = Path(sys._MEIPASS) / "ICO" / "雾蒙蒙宇宙第一美女.ico"
            else:
                icon_path = Path(__file__).parent.parent / "ICO" / "雾蒙蒙宇宙第一美女.ico"
            if icon_path.exists():
                self.iconbitmap(str(icon_path))
        except Exception:
            pass

        # 不再使用整窗透明；整窗 alpha 会让文字看起来像低分辨率/发糊。
        # 毛玻璃感改用浅色玻璃面板 + Windows Acrylic，优先保证文字清晰。
        try:
            self.attributes("-alpha", 1.0)
        except Exception:
            pass

        self.data_file = get_data_file()
        self.state = self.load_state()
        self.current_id = self.state.get("current_id")

        if not self.current_note():
            if self.state["notes"]:
                self.current_id = self.state["notes"][0]["id"]
            else:
                note = make_note()
                self.state["notes"].append(note)
                self.current_id = note["id"]

        # rail state
        self.anchors = []
        self.anchor_anim = {}
        self.rail_open = False
        self.mouse_y = None
        self.hovered_key = None
        self.animating = False

        # preview state
        self.preview_anchor = None
        self.preview_current_y = None
        self.preview_target_y = None
        self.preview_card_w = 620
        self.preview_card_min_h = 154
        self.preview_card_h = self.preview_card_min_h

        self.save_after_id = None
        self.loading_note = False

        # 软件内玻璃右键菜单状态
        self.context_popup = None
        self.context_note_id = None

        # 软件内重命名对话框状态
        self.rename_popup = None
        self.rename_entry = None
        self.rename_note_id = None

        # 查找功能状态
        self.find_popup = None
        self.find_var = None
        self.find_last_index = "1.0"

        # 左下角“锚点：N”点击后显示的全部标题目录
        self.anchor_list_popup = None
        self.anchor_list_canvas = None

        # 左上角侧栏图标按钮状态
        self.sidebar_icon_canvas = None

        # 左侧文件区宽度：默认更窄，并支持鼠标拖拽调节
        self.sidebar_width = int(self.state.get("sidebar_width", 170))
        self.sidebar_saved_width = self.sidebar_width
        self.sidebar_collapsed = False
        self.sidebar_min_width = 92
        self.sidebar_max_width = 360
        self.resizing_sidebar = False
        self.resize_start_x = 0
        self.resize_start_width = self.sidebar_width

        self.setup_theme()

        # 正文跳转动画状态
        self.scroll_anim_after_id = None
        self.title_bounce_after_ids = []
        self.title_bounce_fonts = []
        self.build_bounce_fonts()

        self.build_ui()
        self.bind_events()

        self.refresh_note_list()
        self.load_current_note_to_ui()

        self.after(120, self.apply_blur_effect)
        self.after(120, self.rebuild_anchors)

    # ---------------- theme ----------------

    def setup_theme(self):
        # 全局统一使用更适合界面显示的微软雅黑 UI。
        # 菜单、列表、正文、预览卡片保持同一字体风格。
        ui_family = "Microsoft YaHei UI"
        mono_family = "Microsoft YaHei UI"

        self.ui_font = tkfont.Font(family=ui_family, size=13)
        self.small_font = tkfont.Font(family=ui_family, size=12)
        self.title_font = tkfont.Font(family=ui_family, size=14, weight="bold")
        self.card_title_font = tkfont.Font(family=ui_family, size=16, weight="bold")
        self.card_body_font = tkfont.Font(family=ui_family, size=14)
        self.editor_font = tkfont.Font(family=mono_family, size=14)
        self.anchor_title_font = tkfont.Font(
            family=mono_family,
            size=15,
        )
        self.editor_bold_font = tkfont.Font(
            family=mono_family,
            size=14,
            weight="bold",
        )

        self.colors = {
            "window": "#eef3f8",
            "glass": "#f9fbff",
            "glass_2": "#f4f8fc",
            "paper": "#ffffff",
            "stroke": "#dce4ee",
            "stroke_soft": "#edf2f7",
            "text": "#454a52",
            "muted": "#8a8f98",
            "dash": "#c6c9ce",
            "dash_mid": "#90949a",
            "dash_active": "#4b515a",
            "select": "#e8f1ff",
            "card_shadow": "#d8dde5",
        }

        self.configure(bg=self.colors["window"])

    def build_bounce_fonts(self):
        """
        标题定位提示：不再做字号弹跳。
        保留方法是为了兼容原调用逻辑，实际提示改为淡蓝色背景。
        """
        self.title_bounce_fonts = []

    def apply_blur_effect(self):
        # 保持实色窗口，避免 Acrylic 背景让界面产生朦胧感。
        return


    def glass_frame(self, parent, **kwargs):
        return RoundedPanel(
            parent,
            fill=self.colors["glass"],
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            border_width=1,
            inset=4,
            **kwargs,
        )

    def make_button(self, parent, text, command, min_width=0):
        return RoundedButton(
            parent,
            text=text,
            command=command,
            font=self.ui_font,
            fill="#ffffff",
            active_fill="#eef4fb",
            foreground=self.colors["text"],
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            padx=16,
            pady=10,
            min_width=min_width,
        )

    def make_rounded_entry(self, parent, *, textvariable=None, width=28):
        box = RoundedPanel(
            parent,
            fill="#ffffff",
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            border_width=1,
            inset=4,
        )
        entry = tk.Entry(
            box.content,
            textvariable=textvariable,
            font=self.ui_font,
            bd=0,
            relief=tk.FLAT,
            bg="#ffffff",
            fg=self.colors["text"],
            insertbackground=self.colors["text"],
            highlightthickness=0,
            width=width,
        )
        entry.pack(fill=tk.BOTH, expand=True, padx=10, pady=6)
        return box, entry

    # ---------------- UI ----------------

    def build_ui(self):
        self.root_pad = tk.Frame(self, bg=self.colors["window"])
        self.root_pad.pack(fill=tk.BOTH, expand=True, padx=16, pady=16)

        self.topbar = self.glass_frame(self.root_pad)
        self.topbar.pack(side=tk.TOP, fill=tk.X, pady=(0, 14))

        # 标题不再放在顶部输入框里。
        # 当前文档名使用 F2 进行重命名。
        self.title_var = tk.StringVar()

        # 左侧：只保留文件栏开关，始终靠左。
        self.sidebar_btn = self.make_button(
            self.topbar.content,
            "Hide",
            self.toggle_sidebar,
            min_width=112,
        )
        self.sidebar_btn.pack(side=tk.LEFT, padx=(16, 10), pady=12)

        # 右侧：顶部 / 底部快速跳转。
        self.top_bottom_btn = self.make_button(
            self.topbar.content,
            "Bottom",
            self.toggle_top_bottom,
            min_width=124,
        )
        self.top_bottom_btn.pack(
            side=tk.RIGHT,
            padx=(10, 16),
            pady=12,
        )

        # 中间：标题栏操作按钮严格居中。
        self.topbar_center = tk.Frame(
            self.topbar.content,
            bg=self.colors["glass"],
            bd=0,
            highlightthickness=0,
        )
        self.topbar_center.place(
            relx=0.5,
            rely=0.5,
            anchor="center",
        )

        self.open_btn = self.make_button(
            self.topbar_center,
            "Open",
            self.open_file,
        )
        self.open_btn.pack(side=tk.LEFT, padx=4)

        self.new_btn = self.make_button(
            self.topbar_center,
            "New",
            self.new_note,
        )
        self.new_btn.pack(side=tk.LEFT, padx=4)

        self.export_btn = self.make_button(
            self.topbar_center,
            "Export",
            self.export_note,
        )
        self.export_btn.pack(side=tk.LEFT, padx=4)

        self.close_btn = self.make_button(
            self.topbar_center,
            "Close",
            self.close_note,
        )
        self.close_btn.pack(side=tk.LEFT, padx=4)

        self.delete_btn = self.make_button(
            self.topbar_center,
            "Del",
            self.delete_note,
        )
        self.delete_btn.pack(side=tk.LEFT, padx=4)

        self.main = tk.Frame(self.root_pad, bg=self.colors["window"])
        self.main.pack(fill=tk.BOTH, expand=True)

        self.sidebar = self.glass_frame(self.main, width=self.sidebar_width)
        self.sidebar.pack(side=tk.LEFT, fill=tk.Y, padx=(0, 0))
        self.sidebar.pack_propagate(False)

        self.splitter = tk.Frame(
            self.main,
            width=8,
            bg=self.colors["window"],
            cursor="sb_h_double_arrow",
        )
        self.splitter.pack(side=tk.LEFT, fill=tk.Y, padx=(4, 8))

        self.splitter_line = tk.Frame(
            self.splitter,
            width=2,
            bg=self.colors["stroke"],
            cursor="sb_h_double_arrow",
        )
        self.splitter_line.place(relx=0.5, rely=0.0, relheight=1.0, anchor="n")

        self.note_listbox = tk.Listbox(
            self.sidebar.content,
            activestyle="none",
            borderwidth=0,
            highlightthickness=0,
            font=self.ui_font,
            selectmode=tk.SINGLE,
            exportselection=False,
            bg=self.colors["glass"],
            fg=self.colors["text"],
            selectbackground=self.colors["select"],
            selectforeground=self.colors["text"],
        )
        self.note_listbox.pack(fill=tk.BOTH, expand=True, padx=12, pady=12)

        self.editor_shell = self.glass_frame(self.main)
        self.editor_shell.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)

        self.hint = tk.Label(
            self.editor_shell.content,
            text="Trying to do better, Future's me, at future wait me.......",
            font=self.small_font,
            bg=self.colors["glass"],
            fg=self.colors["muted"],
            anchor="w",
        )
        self.hint.pack(side=tk.TOP, fill=tk.X, padx=16, pady=(12, 10))

        self.editor_frame = RoundedPanel(
            self.editor_shell.content,
            fill=self.colors["paper"],
            outline=self.colors["stroke_soft"],
            radius=UI_RADIUS,
            border_width=1,
            inset=5,
        )
        self.editor_frame.pack(fill=tk.BOTH, expand=True, padx=12, pady=(0, 12))

        self.rail = tk.Canvas(
            self.editor_frame.content,
            width=72,
            bg=self.colors["paper"],
            highlightthickness=0,
            bd=0,
        )
        self.rail.pack(side=tk.LEFT, fill=tk.Y)

        self.rail_text_divider = tk.Frame(
            self.editor_frame.content,
            width=1,
            bg=self.colors["stroke_soft"],
        )
        self.rail_text_divider.pack(side=tk.LEFT, fill=tk.Y, padx=(0, 2))

        self.text_frame = tk.Frame(self.editor_frame.content, bg=self.colors["paper"])
        self.text_frame.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)

        self.text = tk.Text(
            self.text_frame,
            wrap=tk.WORD,
            undo=True,
            maxundo=200,
            font=self.editor_font,
            borderwidth=0,
            highlightthickness=0,
            padx=20,
            pady=20,
            bg=self.colors["paper"],
            fg=self.colors["text"],
            insertbackground=self.colors["text"],
            selectbackground="#cfe2ff",
            spacing1=1,
            spacing2=1,
            spacing3=4,
        )
        self.text.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)

        self.text.tag_configure(
            "anchor_bounce",
            background="#dbeafe",
            foreground=self.colors["text"],
        )

        # 真正的富文本标签：不会在正文里插入 ** 或 ~~。
        self.text.tag_configure(
            "rich_bold",
            font=self.editor_bold_font,
        )
        self.text.tag_configure(
            "rich_strike",
            overstrike=True,
        )

        # =-= 标题行：默认比正文大 1 号
        self.text.tag_configure(
            "anchor_title",
            font=self.anchor_title_font,
        )

        # Ctrl+F 查找提示
        self.text.tag_configure(
            "search_match",
            background="#e8f1ff",
        )
        self.text.tag_configure(
            "search_current",
            background="#bcd7ff",
        )

        self.scrollbar = tk.Scrollbar(
            self.text_frame,
            orient=tk.VERTICAL,
            command=self.on_scrollbar,
            bd=0,
            relief=tk.FLAT,
            troughcolor=self.colors["glass_2"],
            bg="#c9d6e3",
            activebackground="#aebdca",
            highlightthickness=0,
        )
        self.scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        self.text.configure(yscrollcommand=self.on_text_scroll)

        # 预览卡片：放在 editor_frame 上层，出现时覆盖正文一小块区域
        self.preview = tk.Canvas(
            self.editor_frame.content,
            width=self.preview_card_w,
            height=self.preview_card_h,
            bg=self.colors["paper"],
            highlightthickness=0,
            bd=0,
        )
        self.preview.place_forget()

        self.statusbar = tk.Frame(self.root_pad, bg=self.colors["window"])
        self.statusbar.pack(side=tk.BOTTOM, fill=tk.X, pady=(12, 0))

        self.anchor_status = tk.Label(
            self.statusbar,
            text="锚点：0",
            font=self.small_font,
            bg=self.colors["window"],
            fg=self.colors["muted"],
            cursor="hand2",
            padx=4,
            pady=2,
        )
        self.anchor_status.pack(side=tk.LEFT)
        self.anchor_status.bind(
            "<Button-1>",
            self.toggle_anchor_list_popup,
        )
        self.anchor_status.bind(
            "<Enter>",
            lambda _e: self.anchor_status.configure(
                fg=self.colors["text"],
            ),
        )
        self.anchor_status.bind(
            "<Leave>",
            lambda _e: self.anchor_status.configure(
                fg=self.colors["muted"],
            ),
        )

        self.save_status = tk.Label(
            self.statusbar,
            text="已保存",
            font=self.small_font,
            bg=self.colors["window"],
            fg=self.colors["muted"],
        )
        self.save_status.pack(side=tk.RIGHT)

    # ---------------- binds ----------------

    def bind_events(self):
        self.protocol("WM_DELETE_WINDOW", self.on_close)

        self.note_listbox.bind("<<ListboxSelect>>", self.on_select_note)

        # 文件列表不再提供右键菜单。
        # F2 用于重命名，Export 按钮用于导出当前文档。
        self.bind(
            "<Button-1>",
            self._dismiss_anchor_list_on_global_click,
            add="+",
        )

        self.splitter.bind("<ButtonPress-1>", self.start_sidebar_resize)
        self.splitter.bind("<B1-Motion>", self.resize_sidebar)
        self.splitter.bind("<ButtonRelease-1>", self.stop_sidebar_resize)
        self.splitter_line.bind("<ButtonPress-1>", self.start_sidebar_resize)
        self.splitter_line.bind("<B1-Motion>", self.resize_sidebar)
        self.splitter_line.bind("<ButtonRelease-1>", self.stop_sidebar_resize)

        self.text.bind("<<Modified>>", self.on_text_modified)
        self.text.bind("<KeyRelease>", lambda e: self.after(20, self.rebuild_anchors))
        self.text.bind(
            "<ButtonRelease-1>",
            lambda e: self.after(20, self.rebuild_anchors),
        )

        for ev in ("<MouseWheel>", "<Button-4>", "<Button-5>"):
            self.text.bind(ev, lambda e: self.after(20, self.update_anchor_targets))
            self.rail.bind(ev, self.on_mouse_wheel_in_rail)

        self.rail.bind("<Enter>", self.on_rail_enter)
        self.rail.bind("<Leave>", self.on_rail_leave)
        self.rail.bind("<Motion>", self.on_rail_motion)
        self.rail.bind("<Button-1>", self.on_rail_click)
        self.rail.bind("<Configure>", lambda e: self.draw_rail())

        self.bind("<Control-a>", self.select_all_text)
        self.bind("<Control-A>", self.select_all_text)
        self.bind("<Control-s>", self.manual_save)
        self.bind("<Control-S>", self.manual_save)
        self.bind("<Control-f>", self.open_find_popup)
        self.bind("<Control-F>", self.open_find_popup)
        self.bind("<Control-n>", lambda e: self.new_note())
        self.bind("<Control-N>", lambda e: self.new_note())
        self.bind("<Control-b>", lambda e: self.apply_bold())
        self.bind("<Control-B>", lambda e: self.apply_bold())
        self.bind("<Control-d>", lambda e: self.apply_strikethrough())
        self.bind("<Control-D>", lambda e: self.apply_strikethrough())
        self.bind("<F2>", lambda e: self.rename_current_note())
        self.bind("<Home>", lambda e: self.scroll_to_top())
        self.bind("<End>", lambda e: self.scroll_to_bottom())
        self.bind("<Control-Home>", lambda e: self.scroll_to_top())
        self.bind("<Control-End>", lambda e: self.scroll_to_bottom())

    # ---------------- persistence ----------------

    def load_state(self):
        if not self.data_file.exists():
            return default_state()
        try:
            with self.data_file.open("r", encoding="utf-8") as f:
                data = json.load(f)
            if "notes" not in data or not isinstance(data["notes"], list):
                return default_state()
            return data
        except Exception:
            return default_state()

    def persist_state(self):
        tmp = self.data_file.with_suffix(".tmp")
        with tmp.open("w", encoding="utf-8") as f:
            json.dump(self.state, f, ensure_ascii=False, indent=2)
        tmp.replace(self.data_file)

    def current_note(self):
        for note in self.state["notes"]:
            if note["id"] == self.current_id:
                return note
        return None

    def save_current_ui_to_state(self):
        note = self.current_note()
        if not note:
            return

        # 标题由左侧文件区右键菜单“重命名”维护。
        note["content"] = self.text.get("1.0", "end-1c")
        note["formats"] = {
            "bold": self.serialize_tag_ranges("rich_bold"),
            "strike": self.serialize_tag_ranges("rich_strike"),
        }
        note["updated_at"] = now_ms()
        self.state["current_id"] = self.current_id
        self.state["sidebar_width"] = self.sidebar_width

    def write_note_to_source_file(self, note, target_path=None):
        """
        将当前笔记真正写入磁盘文件。

        - 已通过 Open 打开的文件：保存回原文件。
        - 新建笔记：第一次手动保存时由用户选择保存路径。
        """
        if not note:
            return False

        content = self.text.get("1.0", "end-1c")
        note["content"] = content

        path = Path(target_path or note.get("source_file", ""))
        if not str(path):
            return False

        encoding = note.get("encoding") or "utf-8"

        try:
            path.write_text(content, encoding=encoding)
        except UnicodeEncodeError:
            # 原文件编码无法容纳当前内容时，自动改用 UTF-8。
            encoding = "utf-8"
            path.write_text(content, encoding=encoding)
        except Exception as exc:
            messagebox.showerror(APP_NAME, f"保存失败：{exc}")
            return False

        note["source_file"] = str(path)
        note["encoding"] = encoding
        note["title"] = path.stem or note.get("title") or "未命名笔记"
        note["updated_at"] = now_ms()
        return True

    def manual_save(self, event=None):
        """
        保存按钮 / Ctrl+S。

        这和后台自动保存不同：
        - 后台自动保存只写软件自己的 JSON 工作区。
        - 手动保存会真正写回磁盘文件。
        """
        self.save_current_ui_to_state()
        note = self.current_note()
        if not note:
            return "break"

        source_file = note.get("source_file")

        if not source_file:
            safe_title = re.sub(
                r'[\\/:*?"<>|]+',
                "_",
                note.get("title") or "未命名笔记",
            )

            path = filedialog.asksaveasfilename(
                title="保存文档",
                defaultextension=".txt",
                initialfile=f"{safe_title}.txt",
                filetypes=[
                    ("Text File", "*.txt"),
                    ("Markdown File", "*.md"),
                    ("Python File", "*.py"),
                    ("All Files", "*.*"),
                ],
            )

            if not path:
                self.save_status.configure(text="已取消保存")
                self.after(
                    1200,
                    lambda: self.save_status.configure(text="已保存到工作区"),
                )
                return "break"

            source_file = path

        if self.write_note_to_source_file(note, source_file):
            self.persist_state()
            self.refresh_note_list()
            self.save_status.configure(text="已保存到文件")
            self.after(
                1600,
                lambda: self.save_status.configure(text="已保存"),
            )

        return "break"

    def schedule_save(self):
        self.save_status.configure(text="保存中…")
        if self.save_after_id:
            self.after_cancel(self.save_after_id)
        self.save_after_id = self.after(160, self.save_now)

    def save_now(self):
        if self.save_after_id:
            try:
                self.after_cancel(self.save_after_id)
            except Exception:
                pass
            self.save_after_id = None
        self.save_current_ui_to_state()
        self.persist_state()
        self.refresh_note_list()
        self.save_status.configure(text="已保存到工作区")
        return "break"

    # ---------------- text formatting ----------------

    def serialize_tag_ranges(self, tag_name):
        """
        将 Text 标签范围保存为字符偏移。
        重新打开笔记后可以恢复真正的加粗和删除线。
        """
        result = []
        ranges = self.text.tag_ranges(tag_name)

        for i in range(0, len(ranges), 2):
            start = str(ranges[i])
            end = str(ranges[i + 1])

            try:
                start_offset = int(self.text.count("1.0", start, "chars")[0])
                end_offset = int(self.text.count("1.0", end, "chars")[0])
            except Exception:
                continue

            if end_offset > start_offset:
                result.append([start_offset, end_offset])

        return result

    def restore_formatting(self, note):
        """从笔记数据恢复真正的富文本格式。"""
        self.text.tag_remove("rich_bold", "1.0", tk.END)
        self.text.tag_remove("rich_strike", "1.0", tk.END)

        formats = note.get("formats") or {}
        total_chars = len(self.text.get("1.0", "end-1c"))

        mapping = {
            "bold": "rich_bold",
            "strike": "rich_strike",
        }

        for key, tag_name in mapping.items():
            for item in formats.get(key, []):
                if not isinstance(item, (list, tuple)) or len(item) != 2:
                    continue

                try:
                    start_offset = max(0, min(int(item[0]), total_chars))
                    end_offset = max(start_offset, min(int(item[1]), total_chars))
                except (TypeError, ValueError):
                    continue

                if end_offset > start_offset:
                    start = f"1.0+{start_offset}c"
                    end = f"1.0+{end_offset}c"
                    self.text.tag_add(tag_name, start, end)

    def selection_is_fully_tagged(self, tag_name, start, end):
        """判断整个选区是否已经拥有指定格式。"""
        tagged_range = self.text.tag_nextrange(tag_name, start, end)
        if not tagged_range:
            return False

        range_start, range_end = tagged_range
        return (
            self.text.compare(range_start, "<=", start)
            and self.text.compare(range_end, ">=", end)
        )

    def toggle_selection_tag(self, tag_name, action_name):
        """
        给选中文字切换真实格式。
        再按一次快捷键可以取消格式。
        """
        self.text.focus_set()

        try:
            start = self.text.index(tk.SEL_FIRST)
            end = self.text.index(tk.SEL_LAST)
        except tk.TclError:
            self.save_status.configure(text=f"请先选择要{action_name}的文字")
            self.after(1400, lambda: self.save_status.configure(text="已保存"))
            return "break"

        if self.text.compare(start, "==", end):
            return "break"

        if self.selection_is_fully_tagged(tag_name, start, end):
            self.text.tag_remove(tag_name, start, end)
        else:
            self.text.tag_add(tag_name, start, end)

        # 维持选区，方便连续操作
        self.text.tag_remove(tk.SEL, "1.0", tk.END)
        self.text.tag_add(tk.SEL, start, end)
        self.text.mark_set(tk.INSERT, end)

        self.schedule_save()
        return "break"

    def apply_bold(self):
        """Ctrl+B：真正加粗/取消加粗，不插入星号。"""
        return self.toggle_selection_tag("rich_bold", "加粗")

    def apply_strikethrough(self):
        """Ctrl+D：真正添加/取消删除线，不插入波浪号。"""
        return self.toggle_selection_tag("rich_strike", "添加删除线")

    def select_all_text(self, event=None):
        """Ctrl+A：全选正文。"""
        self.text.focus_set()
        self.text.tag_remove(tk.SEL, "1.0", tk.END)
        self.text.tag_add(tk.SEL, "1.0", "end-1c")
        self.text.mark_set(tk.INSERT, "end-1c")
        self.text.see("1.0")
        return "break"

    # ---------------- find ----------------

    def clear_search_highlights(self):
        self.text.tag_remove("search_match", "1.0", tk.END)
        self.text.tag_remove("search_current", "1.0", tk.END)

    def highlight_all_matches(self, keyword):
        self.clear_search_highlights()

        if not keyword:
            return []

        matches = []
        start = "1.0"

        while True:
            index = self.text.search(
                keyword,
                start,
                stopindex=tk.END,
                nocase=True,
            )
            if not index:
                break

            end = f"{index}+{len(keyword)}c"
            self.text.tag_add("search_match", index, end)
            matches.append((index, end))
            start = end

        return matches

    def open_find_popup(self, event=None):
        """Ctrl+F：在软件内部显示统一 R 角的查找框。"""
        if self.find_popup is not None:
            try:
                self.find_popup.lift()
                self.find_entry.focus_set()
                self.find_entry.select_range(0, tk.END)
                return "break"
            except Exception:
                self.find_popup = None

        popup_w = 650
        popup_h = 118

        popup = RoundedPanel(
            self.root_pad,
            width=popup_w,
            height=popup_h,
            fill=self.colors["glass"],
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            border_width=1,
            inset=6,
        )
        popup.pack_propagate(False)
        self.find_popup = popup

        self.find_var = tk.StringVar()

        try:
            selected = self.text.get(tk.SEL_FIRST, tk.SEL_LAST)
            if selected and "\n" not in selected and len(selected) <= 80:
                self.find_var.set(selected)
        except tk.TclError:
            pass

        entry_box, self.find_entry = self.make_rounded_entry(
            popup.content,
            textvariable=self.find_var,
            width=30,
        )
        entry_box.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(12, 10), pady=14)

        next_btn = self.make_button(popup.content, "下一处", self.find_next)
        next_btn.pack(side=tk.LEFT, padx=(0, 8), pady=14)

        close_btn = self.make_button(popup.content, "关闭", self.close_find_popup)
        close_btn.pack(side=tk.LEFT, padx=(0, 12), pady=14)

        self.root_pad.update_idletasks()
        x = max(4, self.root_pad.winfo_width() - popup_w - 12)
        y = 10
        popup.place(x=x, y=y, width=popup_w, height=popup_h)
        popup.lift()

        self.find_entry.bind("<Return>", lambda e: self.find_next())
        self.find_entry.bind("<Escape>", lambda e: self.close_find_popup())

        self.find_last_index = "1.0"
        self.find_entry.focus_set()
        self.find_entry.select_range(0, tk.END)

        if self.find_var.get():
            self.highlight_all_matches(self.find_var.get())

        return "break"

    def find_next(self):
        if self.find_var is None:
            return "break"

        keyword = self.find_var.get()
        if not keyword:
            return "break"

        matches = self.highlight_all_matches(keyword)
        if not matches:
            self.save_status.configure(text="未找到")
            self.after(1200, lambda: self.save_status.configure(text="已保存"))
            return "break"

        start_from = self.text.index(tk.INSERT)
        found = self.text.search(
            keyword,
            start_from,
            stopindex=tk.END,
            nocase=True,
        )

        # 到底后从头循环查找
        if not found:
            found = self.text.search(
                keyword,
                "1.0",
                stopindex=tk.END,
                nocase=True,
            )

        if not found:
            return "break"

        end = f"{found}+{len(keyword)}c"
        self.text.tag_remove("search_current", "1.0", tk.END)
        self.text.tag_add("search_current", found, end)

        self.text.tag_remove(tk.SEL, "1.0", tk.END)
        self.text.tag_add(tk.SEL, found, end)
        self.text.mark_set(tk.INSERT, end)
        self.text.see(found)
        self.text.focus_set()
        return "break"

    def close_find_popup(self):
        self.clear_search_highlights()

        if self.find_popup is not None:
            try:
                self.find_popup.destroy()
            except Exception:
                pass

        self.find_popup = None
        self.find_var = None
        self.text.focus_set()
        return "break"

    # ---------------- quick navigation ----------------

    def update_top_bottom_button(self):
        """
        一个按钮在“顶部 / 底部”之间切换：
        - 当前靠近顶部时，按钮显示“底部”
        - 当前不在顶部时，按钮显示“顶部”
        """
        try:
            first, last = self.text.yview()
        except Exception:
            return

        if first <= 0.02:
            self.top_bottom_btn.configure(text="Bottom")
        else:
            self.top_bottom_btn.configure(text="Top")

    def ease_out_cubic(self, t):
        return 1 - pow(1 - t, 3)

    def cancel_scroll_animation(self):
        if self.scroll_anim_after_id:
            try:
                self.after_cancel(self.scroll_anim_after_id)
            except Exception:
                pass
            self.scroll_anim_after_id = None

    def smooth_scroll_to_fraction(self, target, duration=260, on_done=None):
        """
        快速滚动动画，不再硬切。
        target: Text.yview_moveto 需要的 0~1 小数。
        """
        self.cancel_scroll_animation()

        try:
            start = self.text.yview()[0]
        except Exception:
            start = 0.0

        target = max(0.0, min(1.0, float(target)))
        frames = max(8, int(duration / 15))
        frame = 0

        def step():
            nonlocal frame
            frame += 1
            t = min(1.0, frame / frames)
            eased = self.ease_out_cubic(t)
            value = start + (target - start) * eased

            self.text.yview_moveto(value)
            self.update_anchor_targets()
            self.update_top_bottom_button()

            if frame < frames:
                self.scroll_anim_after_id = self.after(15, step)
            else:
                self.scroll_anim_after_id = None
                self.text.yview_moveto(target)
                self.update_anchor_targets()
                self.update_top_bottom_button()
                if on_done:
                    on_done()

        step()

    def smooth_scroll_to_line(self, line, center=True, duration=220, on_done=None):
        """
        快速滚到指定行附近。
        center=True 时，会尽量把目标行放到视口中间偏上，不是贴到最顶。
        """
        total_lines = self.get_total_lines()
        line = max(1, min(int(line), total_lines))

        try:
            visible_lines = max(6, int(self.text.winfo_height() / max(1, self.editor_font.metrics("linespace"))))
        except Exception:
            visible_lines = 18

        if center:
            first_line = max(1, line - visible_lines // 3)
        else:
            first_line = line

        target = (first_line - 1) / max(1, total_lines)
        self.smooth_scroll_to_fraction(target, duration=duration, on_done=on_done)

        # 动画开始时先把插入点设过去，方便键盘继续编辑
        self.text.mark_set(tk.INSERT, f"{line}.0")

    def toggle_top_bottom(self):
        """
        一个按钮完成顶部/底部快速穿梭动画。
        按钮文字只显示“顶部”或“底部”，不再显示“去/回”。
        """
        try:
            first, last = self.text.yview()
        except Exception:
            first, last = 0.0, 1.0

        if first <= 0.02:
            self.scroll_to_bottom()
        else:
            self.scroll_to_top()

        return "break"

    def scroll_to_top(self):
        self.text.focus_set()
        self.text.mark_set(tk.INSERT, "1.0")
        self.smooth_scroll_to_fraction(0.0, duration=280)
        return "break"

    def scroll_to_bottom(self):
        self.text.focus_set()
        self.text.mark_set(tk.INSERT, "end-1c")
        self.smooth_scroll_to_fraction(1.0, duration=280)
        return "break"

    def clear_title_bounce(self):
        for after_id in self.title_bounce_after_ids:
            try:
                self.after_cancel(after_id)
            except Exception:
                pass
        self.title_bounce_after_ids = []
        self.text.tag_remove("anchor_bounce", "1.0", tk.END)

    def bounce_title_line(self, line):
        """
        跳转到 =-= 标题后，不再跳跃。
        改为淡蓝色背景提示，短暂停留后自动恢复。
        """
        self.clear_title_bounce()

        line_start = f"{line}.0"
        # 覆盖到下一行开头，包含换行符，让背景色尽量铺满整行。
        line_end = f"{line + 1}.0"

        def apply_highlight():
            self.text.tag_remove("anchor_bounce", "1.0", tk.END)
            self.text.tag_configure(
                "anchor_bounce",
                background="#dbeafe",
                foreground=self.colors["text"],
            )
            self.text.tag_add("anchor_bounce", line_start, line_end)
            self.text.see(line_start)

        after_id = self.after(0, apply_highlight)
        self.title_bounce_after_ids.append(after_id)

        cleanup_id = self.after(850, self.clear_title_bounce)
        self.title_bounce_after_ids.append(cleanup_id)


    # ---------------- sidebar collapse ----------------

    def toggle_sidebar(self):
        if self.sidebar_collapsed:
            self.expand_sidebar()
        else:
            self.collapse_sidebar()

    def collapse_sidebar(self):
        if self.sidebar_collapsed:
            return

        self.sidebar_saved_width = self.sidebar.winfo_width()
        self.sidebar_collapsed = True

        self.sidebar.pack_forget()
        self.splitter.pack_forget()

        self.sidebar_btn.configure(text="Show")

    def expand_sidebar(self):
        if not self.sidebar_collapsed:
            return

        self.sidebar_collapsed = False

        self.sidebar.configure(width=max(
            self.sidebar_min_width,
            self.sidebar_saved_width
        ))

        self.sidebar.pack(
            side=tk.LEFT,
            fill=tk.Y,
            padx=(0, 0),
            before=self.editor_shell
        )

        self.splitter.pack(
            side=tk.LEFT,
            fill=tk.Y,
            padx=(4, 8),
            before=self.editor_shell
        )

        self.sidebar_btn.configure(text="Hide")

    # ---------------- sidebar resize ----------------

    def start_sidebar_resize(self, event):
        self.resizing_sidebar = True
        self.resize_start_x = event.x_root
        self.resize_start_width = self.sidebar.winfo_width()
        self.splitter_line.configure(bg="#9bbcff")
        return "break"

    def resize_sidebar(self, event):
        if not self.resizing_sidebar:
            return "break"

        delta = event.x_root - self.resize_start_x
        new_width = self.resize_start_width + delta
        new_width = max(self.sidebar_min_width, min(self.sidebar_max_width, new_width))

        self.sidebar_width = int(new_width)
        self.sidebar.configure(width=self.sidebar_width)
        return "break"

    def stop_sidebar_resize(self, event):
        if not self.resizing_sidebar:
            return "break"

        self.resizing_sidebar = False
        self.sidebar_width = int(self.sidebar.winfo_width())
        self.splitter_line.configure(bg=self.colors["stroke"])
        self.schedule_save()
        return "break"

    # ---------------- note list context menu ----------------

    def show_note_context_menu(self, event):
        """
        左侧文件区右键菜单。

        - 菜单显示在软件内部，不再创建独立系统窗口。
        - 右键只记录目标文档，不切换当前正在编辑的文档。
        - 右键列表空白处不会误选最近文件。
        """
        self.hide_context_popup()

        index = self.note_listbox.nearest(event.y)
        if index < 0 or index >= len(self.state["notes"]):
            return "break"

        bbox = self.note_listbox.bbox(index)
        if not bbox:
            return "break"

        _, item_y, _, item_height = bbox
        if not (item_y <= event.y <= item_y + item_height):
            return "break"

        self.context_note_id = self.state["notes"][index]["id"]
        self.show_glass_context_menu(event.x_root, event.y_root)
        return "break"

    def hide_context_popup(self, event=None):
        if self.context_popup is not None:
            try:
                self.context_popup.destroy()
            except Exception:
                pass
            self.context_popup = None

    def widget_is_inside(self, widget, ancestor):
        """判断 widget 是否属于 ancestor 内部。"""
        current = widget
        while current is not None:
            if current is ancestor:
                return True

            try:
                parent_name = current.winfo_parent()
                if not parent_name:
                    break
                current = current._nametowidget(parent_name)
            except Exception:
                break

        return False

    def show_glass_context_menu(self, x_root, y_root):
        """
        软件内部的玻璃右键菜单。
        使用 root_pad 内的 Frame 悬浮显示，不再使用 Toplevel。
        """
        self.hide_context_popup()
        self.root_pad.update_idletasks()

        menu_w = 170
        menu_h = 120

        popup = RoundedPanel(
            self.root_pad,
            width=menu_w,
            height=menu_h,
            fill=self.colors["glass"],
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            border_width=1,
            inset=5,
        )
        popup.pack_propagate(False)
        self.context_popup = popup
        panel = popup.content

        def add_item(text, command):
            # 每一项都使用相同的固定尺寸，避免文字长度造成视觉大小不一致。
            row = tk.Frame(
                panel,
                height=50,
                bg=self.colors["glass"],
                bd=0,
                highlightthickness=0,
                cursor="hand2",
            )
            row.pack(fill=tk.X, padx=4, pady=2)
            row.pack_propagate(False)

            label = tk.Label(
                row,
                text=text,
                font=self.ui_font,
                bg=self.colors["glass"],
                fg=self.colors["text"],
                anchor="w",
                padx=18,
                cursor="hand2",
            )
            label.pack(fill=tk.BOTH, expand=True)

            def set_hover(active):
                color = (
                    self.colors["select"]
                    if active
                    else self.colors["glass"]
                )
                row.configure(bg=color)
                label.configure(bg=color)

            for widget in (row, label):
                widget.bind(
                    "<Enter>",
                    lambda _e: set_hover(True),
                )
                widget.bind(
                    "<Leave>",
                    lambda _e: set_hover(False),
                )

            def on_click(_event):
                note_id = self.context_note_id
                self.hide_context_popup()
                command(note_id)
                return "break"

            row.bind("<Button-1>", on_click)
            label.bind("<Button-1>", on_click)

        add_item("重命名", self.rename_note_by_id)
        add_item("导出", self.export_note_by_id)

        # 把屏幕坐标转换为软件内部坐标
        x = x_root - self.root_pad.winfo_rootx()
        y = y_root - self.root_pad.winfo_rooty()

        max_x = max(0, self.root_pad.winfo_width() - menu_w - 4)
        max_y = max(0, self.root_pad.winfo_height() - menu_h - 4)
        x = max(4, min(x, max_x))
        y = max(4, min(y, max_y))

        popup.place(x=x, y=y, width=menu_w, height=menu_h)
        popup.lift()

    def _dismiss_context_on_global_click(self, event):
        """
        点击软件内其他区域时关闭右键菜单。
        点击菜单自身时不关闭。
        """
        if self.context_popup is None:
            return

        if not self.widget_is_inside(event.widget, self.context_popup):
            self.hide_context_popup()

    def get_note_by_id(self, note_id):
        for note in self.state["notes"]:
            if note["id"] == note_id:
                return note
        return None

    def close_rename_popup(self):
        if self.rename_popup is not None:
            try:
                self.rename_popup.destroy()
            except Exception:
                pass

        self.rename_popup = None
        self.rename_entry = None
        self.rename_note_id = None
        self.text.focus_set()

    def rename_note_by_id(self, note_id):
        """
        软件内部的大号重命名框。
        右键重命名和 F2 都使用此对话框。
        """
        note = self.get_note_by_id(note_id)
        if not note:
            return

        self.hide_context_popup()
        self.close_rename_popup()

        self.rename_note_id = note_id
        old_title = note.get("title") or "未命名笔记"

        popup_w = 520
        popup_h = 230

        overlay = RoundedPanel(
            self.root_pad,
            width=popup_w,
            height=popup_h,
            fill=self.colors["glass"],
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            border_width=1,
            inset=6,
        )
        overlay.pack_propagate(False)
        self.rename_popup = overlay
        panel = overlay.content

        title_row = tk.Frame(panel, bg=self.colors["glass"])
        title_row.pack(fill=tk.X, padx=24, pady=(20, 12))

        title_label = tk.Label(
            title_row,
            text="重命名",
            font=self.title_font,
            bg=self.colors["glass"],
            fg=self.colors["text"],
            anchor="w",
        )
        title_label.pack(side=tk.LEFT)

        close_label = tk.Label(
            title_row,
            text="×",
            font=self.title_font,
            bg=self.colors["glass"],
            fg=self.colors["muted"],
            cursor="hand2",
            padx=8,
        )
        close_label.pack(side=tk.RIGHT)
        close_label.bind("<Button-1>", lambda _e: self.close_rename_popup())

        prompt = tk.Label(
            panel,
            text="输入新的文档名：",
            font=self.ui_font,
            bg=self.colors["glass"],
            fg=self.colors["text"],
            anchor="w",
        )
        prompt.pack(fill=tk.X, padx=24, pady=(0, 8))

        entry_box, entry = self.make_rounded_entry(
            panel,
            width=34,
        )
        entry_box.pack(fill=tk.X, padx=24, pady=(0, 2))
        entry.insert(0, old_title)
        entry.select_range(0, tk.END)
        self.rename_entry = entry

        button_row = tk.Frame(panel, bg=self.colors["glass"])
        button_row.pack(fill=tk.X, padx=24, pady=(18, 20))

        cancel_btn = self.make_button(
            button_row,
            "取消",
            self.close_rename_popup,
        )
        cancel_btn.pack(side=tk.RIGHT)

        ok_btn = self.make_button(
            button_row,
            "确定",
            self.confirm_rename,
        )
        ok_btn.pack(side=tk.RIGHT, padx=(0, 10))

        self.root_pad.update_idletasks()
        x = max(0, (self.root_pad.winfo_width() - popup_w) // 2)
        y = max(0, (self.root_pad.winfo_height() - popup_h) // 2)

        overlay.place(x=x, y=y, width=popup_w, height=popup_h)
        overlay.lift()

        entry.bind("<Return>", lambda _e: self.confirm_rename())
        entry.bind("<Escape>", lambda _e: self.close_rename_popup())
        entry.focus_set()

    def confirm_rename(self):
        note = self.get_note_by_id(self.rename_note_id)
        if not note or self.rename_entry is None:
            self.close_rename_popup()
            return "break"

        new_title = self.rename_entry.get().strip()
        if not new_title:
            self.save_status.configure(text="文档名不能为空")
            self.after(1400, lambda: self.save_status.configure(text="已保存"))
            self.rename_entry.focus_set()
            return "break"

        note["title"] = new_title
        note["updated_at"] = now_ms()

        if note["id"] == self.current_id:
            self.title_var.set(new_title)

        self.refresh_note_list()
        self.save_now()
        self.close_rename_popup()
        return "break"

    def export_note_by_id(self, note_id):
        """
        导出指定文档，不切换当前正在编辑的文档。
        """
        self.save_current_ui_to_state()

        note = self.get_note_by_id(note_id)
        if not note:
            return

        safe_title = re.sub(r'[\\/:*?"<>|]+', "_", note.get("title") or "未命名笔记")
        path = filedialog.asksaveasfilename(
            title="导出笔记",
            defaultextension=".txt",
            initialfile=f"{safe_title}.txt",
            filetypes=[
                ("Text File", "*.txt"),
                ("Markdown File", "*.md"),
                ("All Files", "*.*"),
            ],
        )
        if not path:
            return

        with open(path, "w", encoding="utf-8") as f:
            f.write(note.get("content", ""))

        messagebox.showinfo(APP_NAME, "导出完成。")

    def rename_current_note(self):
        """F2：重命名当前正在编辑的文档。"""
        self.rename_note_by_id(self.current_id)

    # ---------------- note operations ----------------

    def refresh_note_list(self):
        self.note_listbox.delete(0, tk.END)
        for note in self.state["notes"]:
            self.note_listbox.insert(tk.END, note.get("title") or "未命名笔记")

        for i, note in enumerate(self.state["notes"]):
            if note["id"] == self.current_id:
                self.note_listbox.selection_clear(0, tk.END)
                self.note_listbox.selection_set(i)
                self.note_listbox.activate(i)
                self.note_listbox.see(i)
                break

    def load_current_note_to_ui(self):
        self.close_anchor_list_popup()
        note = self.current_note()
        if not note:
            return

        self.loading_note = True
        self.title_var.set(note.get("title", "未命名笔记"))
        self.clear_search_highlights()
        self.text.delete("1.0", tk.END)
        self.text.insert("1.0", note.get("content", ""))
        self.restore_formatting(note)
        self.text.edit_modified(False)
        self.loading_note = False

        self.rebuild_anchors()
        self.save_status.configure(text="已保存")

    def on_select_note(self, event=None):
        self.hide_context_popup()
        if self.loading_note:
            return
        selection = self.note_listbox.curselection()
        if not selection:
            return
        index = selection[0]
        if index >= len(self.state["notes"]):
            return

        self.save_current_ui_to_state()
        self.current_id = self.state["notes"][index]["id"]
        self.state["current_id"] = self.current_id
        self.load_current_note_to_ui()
        self.save_now()

    def open_file(self):
        """
        打开本地文本文件，并作为一条新笔记导入。
        不直接覆盖当前笔记，避免误操作。
        """
        path = filedialog.askopenfilename(
            title="打开文本文件",
            filetypes=[
                ("Text / Markdown / Code", "*.txt *.md *.py *.json *.log *.csv *.yml *.yaml *.toml *.ini"),
                ("Text File", "*.txt"),
                ("Markdown File", "*.md"),
                ("Python File", "*.py"),
                ("All Files", "*.*"),
            ],
        )
        if not path:
            return

        file_path = Path(path)

        content = None
        used_encoding = None
        for enc in ("utf-8", "utf-8-sig", "gbk", "gb18030"):
            try:
                content = file_path.read_text(encoding=enc)
                used_encoding = enc
                break
            except UnicodeDecodeError:
                continue
            except Exception as exc:
                messagebox.showerror(APP_NAME, f"打开失败：{exc}")
                return

        if content is None:
            messagebox.showerror(APP_NAME, "打开失败：无法识别文件编码。")
            return

        self.save_current_ui_to_state()

        title = file_path.stem or "导入文件"
        note = make_note(title, content)
        note["source_file"] = str(file_path)
        note["encoding"] = used_encoding

        self.state["notes"].insert(0, note)
        self.current_id = note["id"]
        self.state["current_id"] = self.current_id

        self.refresh_note_list()
        self.load_current_note_to_ui()
        self.save_now()

    def new_note(self):
        self.save_current_ui_to_state()
        note = make_note("未命名笔记", "")
        self.state["notes"].insert(0, note)
        self.current_id = note["id"]
        self.state["current_id"] = self.current_id
        self.refresh_note_list()
        self.load_current_note_to_ui()
        self.text.focus_set()
        self.save_now()

    def close_note(self):
        """
        关闭当前文档：只从当前工作区移走，不删除磁盘上的原始文件。

        说明：
        - 通过“打开文件”导入的文档，原文件路径保存在 source_file。
          点击关闭只会从本软件的打开列表里移除，不会删除 source_file。
        - 普通新建笔记没有外部原文件。关闭前会提示，避免误以为还能从原路径恢复。
        """
        if len(self.state["notes"]) <= 1:
            messagebox.showinfo(APP_NAME, "至少保留一条打开的文档。")
            return

        note = self.current_note()
        if not note:
            return

        title = note.get("title") or "未命名笔记"
        source_file = note.get("source_file")

        if source_file:
            ok = messagebox.askyesno(
                APP_NAME,
                f"关闭「{title}」吗？\n\n"
                f"这只会从当前列表移除，不会删除原始文件：\n{source_file}"
            )
        else:
            ok = messagebox.askyesno(
                APP_NAME,
                f"关闭「{title}」吗？\n\n"
                "这只会从当前打开列表移除，不会删除电脑上的文件。\n"
                "但这条笔记不是从外部文件打开的，关闭后不会保留在当前列表。"
            )

        if not ok:
            return

        current_index = 0
        for i, n in enumerate(self.state["notes"]):
            if n["id"] == self.current_id:
                current_index = i
                break

        self.state["notes"] = [n for n in self.state["notes"] if n["id"] != self.current_id]

        next_index = min(current_index, len(self.state["notes"]) - 1)
        self.current_id = self.state["notes"][next_index]["id"]
        self.state["current_id"] = self.current_id

        self.refresh_note_list()
        self.load_current_note_to_ui()
        self.save_now()

    def delete_note(self):
        if len(self.state["notes"]) <= 1:
            messagebox.showinfo(APP_NAME, "至少保留一条笔记。")
            return

        note = self.current_note()
        ok = messagebox.askyesno(
            APP_NAME,
            f"确定删除「{note.get('title', '未命名笔记')}」吗？\n\n"
            "删除会从本软件的笔记列表中移除。\n"
            "如果这是通过“打开文件”导入的文档，原始文件不会被删除。"
        )
        if not ok:
            return

        self.state["notes"] = [n for n in self.state["notes"] if n["id"] != self.current_id]
        self.current_id = self.state["notes"][0]["id"]
        self.state["current_id"] = self.current_id
        self.refresh_note_list()
        self.load_current_note_to_ui()
        self.save_now()

    def export_note(self):
        """导出当前正在编辑的文档。"""
        self.export_note_by_id(self.current_id)

    def on_title_changed(self):
        if self.loading_note:
            return
        self.schedule_save()
        self.after(50, self.refresh_note_list)

    def on_text_modified(self, event=None):
        if self.loading_note:
            return
        if self.text.edit_modified():
            self.text.edit_modified(False)
            self.schedule_save()
            self.rebuild_anchors()

    # ---------------- anchor directory ----------------

    def close_anchor_list_popup(self):
        if self.anchor_list_popup is not None:
            try:
                self.anchor_list_popup.destroy()
            except Exception:
                pass

        self.anchor_list_popup = None
        self.anchor_list_canvas = None

    def _dismiss_anchor_list_on_global_click(self, event):
        """点击锚点目录以外的位置时关闭目录。"""
        if self.anchor_list_popup is None:
            return

        # 点击左下角“锚点：N”本身时，由 toggle 方法负责开关。
        if event.widget is self.anchor_status:
            return

        if not self.widget_is_inside(
            event.widget,
            self.anchor_list_popup,
        ):
            self.close_anchor_list_popup()

    def toggle_anchor_list_popup(self, event=None):
        """点击左下角锚点数量，显示或隐藏全部 =-= 标题。"""
        if self.anchor_list_popup is not None:
            self.close_anchor_list_popup()
            return "break"

        self.show_anchor_list_popup()
        return "break"

    def show_anchor_list_popup(self):
        """在软件内部显示所有 =-= 标题。"""
        self.close_anchor_list_popup()

        if not self.anchors:
            self.save_status.configure(text="当前没有 =-= 标题")
            self.after(
                1400,
                lambda: self.save_status.configure(text="已保存"),
            )
            return

        self.root_pad.update_idletasks()

        popup_w = 520
        visible_rows = min(8, len(self.anchors))
        popup_h = 82 + visible_rows * 52
        popup_h = min(510, max(160, popup_h))

        popup = RoundedPanel(
            self.root_pad,
            width=popup_w,
            height=popup_h,
            fill=self.colors["glass"],
            outline=self.colors["stroke"],
            radius=UI_RADIUS,
            border_width=1,
            inset=6,
        )
        popup.pack_propagate(False)
        self.anchor_list_popup = popup

        header = tk.Frame(
            popup.content,
            bg=self.colors["glass"],
        )
        header.pack(fill=tk.X, padx=16, pady=(12, 8))

        title = tk.Label(
            header,
            text=f"全部 =-= 标题（{len(self.anchors)}）",
            font=self.title_font,
            bg=self.colors["glass"],
            fg=self.colors["text"],
            anchor="w",
        )
        title.pack(side=tk.LEFT)

        close_label = tk.Label(
            header,
            text="×",
            font=self.title_font,
            bg=self.colors["glass"],
            fg=self.colors["muted"],
            cursor="hand2",
            padx=8,
        )
        close_label.pack(side=tk.RIGHT)
        close_label.bind(
            "<Button-1>",
            lambda _e: self.close_anchor_list_popup(),
        )

        body = RoundedPanel(
            popup.content,
            fill="#ffffff",
            outline=self.colors["stroke_soft"],
            radius=UI_RADIUS,
            border_width=1,
            inset=5,
        )
        body.pack(
            fill=tk.BOTH,
            expand=True,
            padx=14,
            pady=(0, 14),
        )

        canvas = tk.Canvas(
            body.content,
            bg="#ffffff",
            bd=0,
            highlightthickness=0,
        )
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        self.anchor_list_canvas = canvas

        inner = tk.Frame(
            canvas,
            bg="#ffffff",
            bd=0,
            highlightthickness=0,
        )
        window_id = canvas.create_window(
            (0, 0),
            window=inner,
            anchor="nw",
        )

        def sync_scroll_region(_event=None):
            canvas.configure(scrollregion=canvas.bbox("all"))
            canvas.itemconfigure(
                window_id,
                width=max(1, canvas.winfo_width()),
            )

        inner.bind("<Configure>", sync_scroll_region)
        canvas.bind("<Configure>", sync_scroll_region)

        if len(self.anchors) > visible_rows:
            scrollbar = tk.Scrollbar(
                body.content,
                orient=tk.VERTICAL,
                command=canvas.yview,
                bd=0,
                relief=tk.FLAT,
                troughcolor="#ffffff",
                bg="#c9d6e3",
                activebackground="#aebdca",
                highlightthickness=0,
            )
            scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
            canvas.configure(yscrollcommand=scrollbar.set)

        for index, anchor in enumerate(self.anchors, start=1):
            row = tk.Label(
                inner,
                text=f"{index}.   =-= {anchor['label']}",
                font=self.ui_font,
                bg="#ffffff",
                fg=self.colors["text"],
                anchor="w",
                justify=tk.LEFT,
                padx=18,
                pady=11,
                cursor="hand2",
            )
            row.pack(fill=tk.X, padx=5, pady=2)

            row.bind(
                "<Enter>",
                lambda _e, item=row: item.configure(
                    bg=self.colors["select"],
                ),
            )
            row.bind(
                "<Leave>",
                lambda _e, item=row: item.configure(
                    bg="#ffffff",
                ),
            )
            row.bind(
                "<Button-1>",
                lambda _e, item=anchor: self.jump_from_anchor_list(item),
            )

        def on_mousewheel(event):
            if event.delta:
                canvas.yview_scroll(
                    int(-1 * (event.delta / 120)),
                    "units",
                )
            return "break"

        canvas.bind("<MouseWheel>", on_mousewheel)
        inner.bind("<MouseWheel>", on_mousewheel)

        # 弹层固定出现在左下角“锚点：N”的正上方。
        self.root_pad.update_idletasks()
        status_y = self.statusbar.winfo_y()
        x = 0
        y = max(4, status_y - popup_h - 8)

        popup.place(
            x=x,
            y=y,
            width=popup_w,
            height=popup_h,
        )
        popup.lift()

    def jump_from_anchor_list(self, anchor):
        """点击目录中的标题，跳转到对应 =-= 行。"""
        line = anchor["line"]
        self.close_anchor_list_popup()
        self.text.focus_set()

        self.smooth_scroll_to_line(
            line,
            center=True,
            duration=180,
            on_done=lambda: self.bounce_title_line(line),
        )
        return "break"

    # ---------------- anchors ----------------

    def rebuild_anchors(self):
        old_anim = self.anchor_anim
        content = self.text.get("1.0", "end-1c")
        lines = content.splitlines()

        # 每次重建锚点时，重新标记所有 =-= 标题行
        self.text.tag_remove("anchor_title", "1.0", tk.END)

        raw = []
        for idx, line in enumerate(lines, start=1):
            match = MARKER_PATTERN.match(line)
            if match:
                label = match.group(1).strip() or f"锚点 {len(raw) + 1}"
                raw.append({"line": idx, "label": label})

                # 整个 =-= 标题行比正文大 1 号
                self.text.tag_add(
                    "anchor_title",
                    f"{idx}.0",
                    f"{idx}.end",
                )

        anchors = []
        for i, item in enumerate(raw):
            start_line = item["line"]
            end_line = raw[i + 1]["line"] if i + 1 < len(raw) else len(lines) + 1
            body_lines = []

            for line_no in range(start_line, end_line):
                if line_no == start_line:
                    continue
                if line_no - 1 < 0 or line_no - 1 >= len(lines):
                    continue
                line = lines[line_no - 1].strip()
                if not line:
                    continue
                if MARKER_PATTERN.match(line):
                    break
                body_lines.append(line)

            snippet = " ".join(body_lines).strip()
            if not snippet:
                snippet = "这个锚点下面暂时没有正文内容。"

            key = f"{start_line}:{item['label']}"
            anchors.append({
                "key": key,
                "line": start_line,
                "label": item["label"],
                "snippet": snippet,
            })

            if key not in old_anim:
                old_anim[key] = {
                    "dash": 17.0,
                    "target_dash": 17.0,
                    "weight": 1.8,
                    "target_weight": 1.8,
                    "shade": 0.0,
                    "target_shade": 0.0,
                }

        valid = {a["key"] for a in anchors}
        self.anchor_anim = {k: v for k, v in old_anim.items() if k in valid}
        self.anchors = anchors
        self.anchor_status.configure(text=f"锚点：{len(self.anchors)}")
        self.update_anchor_targets()

    def get_total_lines(self):
        return max(1, int(self.text.index("end-1c").split(".")[0]))

    def get_anchor_y(self, anchor):
        """
        左侧横线紧凑堆叠，并整体垂直居中。

        目标效果：
        - 不再散落在整条左侧栏
        - 多个 "-" 像一组控件一样靠中间
        - 鼠标上下滑动时，视觉焦点更明显
        """
        h = max(1, self.rail.winfo_height())
        count = max(1, len(self.anchors))

        preferred_gap = 17
        min_gap = 9

        # 防止锚点很多时溢出，上下留一点安全边距
        max_group_height = max(1, h - 72)

        if count <= 1:
            gap = 0
            group_height = 0
        else:
            gap = min(preferred_gap, max(min_gap, max_group_height / (count - 1)))
            group_height = gap * (count - 1)

        start_y = h / 2 - group_height / 2

        try:
            index = self.anchors.index(anchor)
        except ValueError:
            index = 0

        return start_y + index * gap

    def get_nearest_anchor(self, y):
        if not self.anchors:
            return None
        return min(self.anchors, key=lambda a: abs(self.get_anchor_y(a) - y))

    # ---------------- rail events ----------------

    def on_rail_enter(self, event):
        self.rail_open = True
        self.mouse_y = event.y
        self.update_anchor_targets()

    def on_rail_leave(self, event):
        self.rail_open = False
        self.mouse_y = None
        self.hovered_key = None
        self.preview_anchor = None
        self.update_anchor_targets()

    def on_rail_motion(self, event):
        self.mouse_y = event.y
        self.update_anchor_targets()

    def on_mouse_wheel_in_rail(self, event):
        self.cancel_scroll_animation()
        if hasattr(event, "delta") and event.delta:
            self.text.yview_scroll(int(-1 * (event.delta / 120)), "units")
        elif getattr(event, "num", None) == 4:
            self.text.yview_scroll(-3, "units")
        elif getattr(event, "num", None) == 5:
            self.text.yview_scroll(3, "units")
        self.after(20, self.update_anchor_targets)
        return "break"

    def on_rail_click(self, event):
        item = self.get_nearest_anchor(event.y)
        if not item:
            return "break"

        y = self.get_anchor_y(item)
        st = self.anchor_anim.get(item["key"], {})
        dash = st.get("dash", 17.0)

        # 必须点击在横条附近，避免点到横条区空白也跳到最近锚点。
        # 纵向：离横条中心不能太远；横向：允许点在线条附近略宽一点。
        x1 = 10
        x2 = x1 + max(28, dash) + 10
        if abs(event.y - y) > 8 or not (0 <= event.x <= x2):
            return "break"

        line = item["line"]
        self.text.focus_set()
        self.mouse_y = event.y
        self.update_anchor_targets()

        # 跳转锚点时：先快速滚到标题附近，再显示整行淡蓝提示
        self.smooth_scroll_to_line(line, center=True, duration=180, on_done=lambda: self.bounce_title_line(line))
        return "break"

    # ---------------- animation ----------------

    def update_anchor_targets(self):
        active = None
        if self.rail_open and self.mouse_y is not None and self.anchors:
            active = self.get_nearest_anchor(self.mouse_y)
            self.hovered_key = active["key"] if active else None
            self.preview_anchor = active
            if active:
                target_y = self.get_anchor_y(active) - self.preview_card_h / 2
                self.preview_target_y = self.clamp_preview_y(target_y)
                if self.preview_current_y is None:
                    self.preview_current_y = self.preview_target_y
        else:
            self.hovered_key = None
            self.preview_anchor = None
            self.preview_target_y = None

        for anchor in self.anchors:
            st = self.anchor_anim[anchor["key"]]

            # 锚点横线整体放大 2 倍
            base_dash = 17.0
            base_weight = 1.8
            target_dash = base_dash
            target_weight = base_weight
            target_shade = 0.0

            if self.rail_open and self.mouse_y is not None:
                y = self.get_anchor_y(anchor)
                distance = abs(self.mouse_y - y)

                # 鼠标滑动时附近项仍然会动
                radius = 90.0
                strength = pow(2.718281828, -((distance / radius) ** 2) * 1.45)

                # 非当前但靠近鼠标的待选项
                target_dash = base_dash + strength * 14.0
                target_weight = base_weight + strength * 0.48
                target_shade = strength * 0.78

                # 当前项：长度和粗细同步放大
                if active and anchor["key"] == active["key"]:
                    target_dash = 56.0
                    target_weight = 3.1
                    target_shade = 1.0

            st["target_dash"] = target_dash
            st["target_weight"] = target_weight
            st["target_shade"] = target_shade

        self.start_animation()

    def start_animation(self):
        if not self.animating:
            self.animating = True
            self.animate_rail()

    def animate_rail(self):
        moving = False
        ease = 0.32

        for st in self.anchor_anim.values():
            for key, target_key in (
                ("dash", "target_dash"),
                ("weight", "target_weight"),
                ("shade", "target_shade"),
            ):
                current = st[key]
                target = st[target_key]
                delta = target - current
                if abs(delta) > 0.04:
                    st[key] = current + delta * ease
                    moving = True
                else:
                    st[key] = target

        if self.preview_target_y is not None:
            if self.preview_current_y is None:
                self.preview_current_y = self.preview_target_y
            delta = self.preview_target_y - self.preview_current_y
            if abs(delta) > 0.5:
                self.preview_current_y += delta * 0.22
                moving = True
            else:
                self.preview_current_y = self.preview_target_y

        self.draw_rail()
        self.draw_preview()

        if moving:
            self.after(16, self.animate_rail)
        else:
            self.animating = False

    # ---------------- drawing ----------------

    def shade_to_color(self, shade):
        """
        shade 0 -> light grey
        shade 1 -> near black
        """
        shade = max(0.0, min(1.0, shade))
        light = 205
        dark = 42
        v = int(light + (dark - light) * shade)
        return f"#{v:02x}{v:02x}{v:02x}"

    def draw_rail(self):
        self.rail.delete("all")
        w = self.rail.winfo_width() or 96
        h = self.rail.winfo_height() or 480

        self.rail.create_rectangle(0, 0, w, h, fill=self.colors["paper"], outline="")

        if not self.anchors:
            self.rail.create_line(10, h / 2, 29, h / 2, fill=self.colors["dash"], width=1.8, capstyle=tk.ROUND)
            return

        for anchor in self.anchors:
            st = self.anchor_anim.get(anchor["key"])
            if not st:
                continue

            y = self.get_anchor_y(anchor)
            dash = st["dash"]
            weight = st["weight"]
            shade = st["shade"]

            x1 = 10
            x2 = x1 + dash
            color = self.shade_to_color(shade)

            self.rail.create_line(
                x1,
                y,
                x2,
                y,
                fill=color,
                width=max(1.8, weight),
                capstyle=tk.ROUND,
            )

    def clamp_preview_y(self, y):
        self.editor_frame.update_idletasks()
        h = max(1, self.editor_frame.winfo_height())
        margin = 10
        return max(margin, min(y, h - self.preview_card_h - margin))

    def draw_preview(self):
        if not self.preview_anchor or self.preview_current_y is None or not self.rail_open:
            self.preview.place_forget()
            return

        x = 76
        y = int(self.preview_current_y)

        # 防止卡片超出右侧太多
        self.editor_frame.update_idletasks()
        frame_w = max(1, self.editor_frame.winfo_width())
        card_w = min(self.preview_card_w, max(360, frame_w - x - 22))
        self.preview.delete("all")
        self.preview.configure(width=card_w, bg=self.colors["paper"])

        title = self.preview_anchor["label"]
        snippet = self.preview_anchor["snippet"]

        title = self.truncate(title, 42)
        snippet = self.truncate(snippet, 130)

        title_id = self.preview.create_text(
            24,
            28,
            text=title,
            anchor="nw",
            fill=self.colors["text"],
            font=self.card_title_font,
            width=card_w - 54,
        )

        title_box = self.preview.bbox(title_id)
        body_y = max(70, title_box[3] + 10 if title_box else 70)

        snippet_id = self.preview.create_text(
            24,
            body_y,
            text=snippet,
            anchor="nw",
            fill=self.colors["muted"],
            font=self.card_body_font,
            width=card_w - 54,
        )

        snippet_box = self.preview.bbox(snippet_id)
        content_bottom = snippet_box[3] if snippet_box else body_y
        card_h = max(self.preview_card_min_h, content_bottom + 26)

        if card_h != self.preview_card_h:
            self.preview_card_h = card_h
            target_y = self.get_anchor_y(self.preview_anchor) - self.preview_card_h / 2
            self.preview_target_y = self.clamp_preview_y(target_y)
            self.preview_current_y = self.preview_target_y

        y = int(self.clamp_preview_y(self.preview_current_y))
        self.preview.configure(height=self.preview_card_h)
        self.preview.place(x=x, y=y)

        # 背景在文字测量完成后绘制，再放到文字下层。
        shadow_id = self.round_rect_canvas(
            self.preview,
            8,
            8,
            card_w - 4,
            self.preview_card_h - 4,
            radius=UI_RADIUS,
            fill=self.colors["card_shadow"],
            outline="",
        )
        card_id = self.round_rect_canvas(
            self.preview,
            4,
            2,
            card_w - 8,
            self.preview_card_h - 10,
            radius=UI_RADIUS,
            fill="#ffffff",
            outline="#dfe3e8",
        )
        self.preview.tag_lower(card_id)
        self.preview.tag_lower(shadow_id)

    def truncate(self, text, limit):
        text = re.sub(r"\s+", " ", text or "").strip()
        if len(text) <= limit:
            return text
        return text[:limit].rstrip() + "..."

    def round_rect_canvas(self, canvas, x1, y1, x2, y2, radius=UI_RADIUS, **kwargs):
        """
        Canvas 画圆角矩形。
        """
        points = [
            x1 + radius, y1,
            x2 - radius, y1,
            x2, y1,
            x2, y1 + radius,
            x2, y2 - radius,
            x2, y2,
            x2 - radius, y2,
            x1 + radius, y2,
            x1, y2,
            x1, y2 - radius,
            x1, y1 + radius,
            x1, y1,
        ]
        return canvas.create_polygon(points, smooth=True, **kwargs)

    # ---------------- scroll ----------------

    def on_scrollbar(self, *args):
        self.cancel_scroll_animation()
        self.text.yview(*args)
        self.after(20, self.update_anchor_targets)

    def on_text_scroll(self, first, last):
        self.scrollbar.set(first, last)
        self.after(20, self.update_anchor_targets)
        self.after(30, self.update_top_bottom_button)

    # ---------------- close ----------------

    def on_close(self):
        self.close_find_popup()
        self.close_rename_popup()
        self.close_anchor_list_popup()
        self.hide_context_popup()
        self.save_now()
        self.destroy()


if __name__ == "__main__":
    enable_high_dpi_awareness()
    app = AnchorNotepadPreview()
    app.mainloop()
