# Zc-Text

单文件 HTML 笔记器，基于 Electron 构建的桌面应用。

## 功能特性

### 核心编辑
- 富文本编辑，支持所见即所得
- 多窗口/标签页管理，支持拖拽排序
- 实时保存状态提示

### 内容插入
- 表格插入（自定义行列数）
- 图片插入（支持拖拽调整大小）
- 代码块插入（支持 13 种语言高亮）
  - Python, SQL, Shell, INI, JSON, JavaScript
  - HTML, CSS, Java, C, C++, Go, Rust

### 格式化工具
- 粗体、下划线、删除线
- 有序列表、无序列表
- 标题导航（扫描 `=-=` 标记的标题）

### 文件操作
- 保存为 HTML 文件
- 打开 HTML/TXT/MD 及多种代码文件
- 导出/打印功能

### 界面特性
- 工具栏按钮自定义排序
- 现代化毛玻璃 UI 设计
- 响应式布局，支持窗口缩放
- 快捷键支持（Ctrl+S 保存，Ctrl+W 关闭窗口等）

## 快速开始

### 开发模式

```bash
cd build
npm install
npm start
```

### 构建可执行文件

```bash
cd build
npm run build
```

构建产物位于 `build/dist/Zc-Text.exe`。

## 项目结构

```
Zc-Text/
├── Code/
│   └── Zc-Text.html          # 核心 HTML 文件（包含全部前端代码）
├── ICO/
│   └── 雾蒙蒙宇宙第一美女.ico  # 应用图标
├── build/
│   ├── main.js                # Electron 主进程
│   ├── preload.js             # 预加载脚本
│   ├── index.html             # 构建用 HTML
│   ├── package.json           # 项目配置
│   └── dist/                  # 构建产物
├── Zc-Text.exe                # 便携版可执行文件
└── README.md
```

## 技术栈

- **前端**: 原生 HTML/CSS/JavaScript，无框架依赖
- **桌面框架**: Electron 35.x
- **构建工具**: electron-builder 26.x

## 使用说明

1. **新建窗口**: 点击标签栏的 `+` 按钮
2. **切换窗口**: 点击标签页或使用快捷键
3. **保存文件**: 点击工具栏「保存」或按 `Ctrl+S`
4. **插入代码块**: 点击工具栏「代码块」，选择语言后插入
5. **标题导航**: 使用 `=-=` 标记标题，点击「标题导航」按钮快速跳转
6. **调整工具栏**: 点击「调整」按钮进入排序模式，拖拽调整按钮位置

## 许可证

MIT License

## 作者

Bells
