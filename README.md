# Zc-Text

V3.0代码彻底重构

技术栈：Python + Tkinter + PyInstaller

一款使用 Python Tkinter 开发的轻量级本地记事本。

Zc-Text 支持多文档管理、自动保存、Markdown 标记、文件导入导出，以及基于 `=-=` 标记生成的可视化锚点导航。适合整理学习笔记、技术文档、代码片段和长文本内容。

## 功能特点

- 多文档笔记管理
- 本地 JSON 自动保存
- 新建、关闭、删除和重命名文档
- 导入常见文本、Markdown、代码和配置文件
- 导出为 `.txt` 或 `.md`
- 可折叠、可拖动调整宽度的文件侧栏
- 左侧锚点导航栏
- 锚点悬停内容预览
- 点击锚点平滑跳转
- 顶部与底部快速跳转
- Markdown 加粗和删除线
- Windows 高 DPI 适配
- 无第三方 Python 依赖

## 界面结构

Zc-Text 主要由三部分组成：

1. **顶部工具栏**  
   提供侧栏切换、关闭、删除、打开文件、新建、加粗、删除线、顶部/底部跳转和保存功能。

2. **左侧文件栏**  
   显示当前笔记列表，可以切换文档、调整宽度、折叠侧栏，并通过右键菜单重命名或导出文档。

3. **正文编辑区**  
   用于编辑文本。正文左侧会根据锚点标记生成导航横线。

## 锚点用法

在正文中单独写一行：

```text
=-= Redis
```

该行会被识别为一个锚点。

示例：

```text
=-= Redis

Redis 是一个高性能的内存数据库。

=-= Docker

Docker 用于打包应用及其运行环境。

=-= Kubernetes

Kubernetes 用于容器编排和服务管理。
```

生成锚点后：

- 左侧会出现对应的短横线
- 鼠标悬停时会显示标题和正文摘要
- 点击横线会平滑跳转到对应位置
- 跳转后的标题行会短暂显示淡蓝色背景

普通文本不会生成锚点，只有单独一行以 `=-=` 开头时才会生效。

## 运行环境

推荐环境：

- Windows 10 或 Windows 11
- Python 3.8 及以上版本
- Tkinter

Windows 官方 Python 通常已经自带 Tkinter。

可以执行下面的命令检查 Tkinter：

```bash
python -m tkinter
```

能够弹出测试窗口，说明 Tkinter 可以正常使用。

Linux 系统缺少 Tkinter 时，可以安装：

```bash
sudo apt install python3-tk
```

界面字体和高 DPI 逻辑主要针对 Windows 优化，其他支持 Tkinter 的系统也可以尝试运行。

## 快速开始

### 1. 克隆项目

```bash
git clone https://github.com/你的用户名/Zc-Text.git
cd Zc-Text
```

### 2. 运行程序

```bash
python Zc-Text_v24.py
```

也可以将主程序重命名为：

```text
Zc-Text.py
```

然后运行：

```bash
python Zc-Text.py
```

## 快捷键

| 快捷键 | 功能 |
|---|---|
| `Ctrl + S` | 保存当前笔记 |
| `Ctrl + N` | 新建笔记 |
| `Ctrl + B` | 添加 Markdown 加粗标记 |
| `Ctrl + D` | 添加 Markdown 删除线标记 |
| `F2` | 重命名当前文档 |
| `Home` | 跳转到顶部 |
| `End` | 跳转到底部 |
| `Ctrl + Home` | 跳转到顶部 |
| `Ctrl + End` | 跳转到底部 |

## Markdown 标记

选中文本后点击“加粗”或按下 `Ctrl + B`：

```text
Redis
```

会变成：

```markdown
**Redis**
```

选中文本后点击“删除线”或按下 `Ctrl + D`：

```text
旧内容
```

会变成：

```markdown
~~旧内容~~
```

当前版本保存的是纯文本和 Markdown 标记，不会写入 HTML 富文本内容。

## 文件操作

### 打开文件

点击“打开文件”，程序会将文件内容作为一条新笔记导入，不会直接覆盖当前笔记。

支持的常见格式包括：

```text
.txt
.md
.py
.json
.log
.csv
.yml
.yaml
.toml
.ini
```

读取文件时会依次尝试：

```text
UTF-8
UTF-8-SIG
GBK
GB18030
```

### 重命名和导出

在左侧文件列表中右键点击文档，可以选择：

- 重命名
- 导出

右键操作不会自动切换当前正在编辑的文档。

### 关闭与删除

“关闭”和“删除”都只会将笔记从 Zc-Text 的笔记列表中移除。

对于通过“打开文件”导入的文档：

- 不会删除电脑上的原始文件
- 不会修改原始文件
- 导入后的内容保存在 Zc-Text 本地数据中

## 数据保存位置

程序会将笔记自动保存到用户目录：

```text
~/.anchor_notepad/notes_preview_v7.json
```

Windows 上通常对应：

```text
C:\Users\你的用户名\.anchor_notepad\notes_preview_v7.json
```

建议在更新程序、重装系统或迁移电脑前备份该文件。

## 项目结构

```text
Zc-Text/
├── Zc-Text_v24.py
└── README.md
```

## 技术实现

- Python
- Tkinter
- JSON
- pathlib
- 正则表达式
- Tkinter Canvas 自绘组件
- Windows 高 DPI 适配

项目没有使用第三方 Python 包，下载后即可运行。

## 当前限制

- Markdown 标记不会在编辑器内直接渲染为富文本
- 当前没有云同步功能
- 当前没有全文搜索功能
- 界面主要针对 Windows 进行优化
- 数据默认保存在本地 JSON 文件中

## 后续计划

- 文档搜索
- 字体大小设置
- 深色模式
- 自动备份
- Markdown 实时预览
- 自定义主题
- 导入和导出完整工作区
- 打包为 Windows `.exe`

## 贡献

欢迎提交 Issue 或 Pull Request。

提交代码前，请确保程序可以正常启动：

```bash
python Zc-Text_v24.py
```

也可以进行语法检查：

```bash
python -m py_compile Zc-Text_v24.py
```
