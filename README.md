# Zc-Text

Win11 原生风格的文本编辑器，支持 `=-=` 标题识别和页面缩略滚动条。

## 功能特性

- ✅ Win11 记事本风格界面
- ✅ 多标签页编辑
- ✅ 打开/保存 `.txt`, `.md`, `.log`, 代码文件
- ✅ `=-=` 标题自动识别
- ✅ 页面缩略滚动条
- ✅ 点击标题跳转
- ✅ 鼠标悬停预览
- ✅ 滚动/跳转动画效果
- ✅ 浅色/深色主题

## 技术栈

- C# + .NET 8
- WinUI 3 / Windows App SDK
- CommunityToolkit.Mvvm

## 项目结构

```
src/ZcText/
├── Views/          # 页面视图
├── Controls/       # 自定义控件
├── Models/         # 数据模型
├── Services/       # 业务服务
├── ViewModels/     # 视图模型
├── Themes/         # 主题资源
└── Utils/          # 工具类
```

## 开发环境

- Visual Studio 2022
- .NET 8 SDK
- Windows App SDK 1.5

## 构建运行

```bash
dotnet build src/ZcText/ZcText.csproj
dotnet run --project src/ZcText/ZcText.csproj
```

## 运行测试

```bash
dotnet test tests/ZcText.Tests/ZcText.Tests.csproj
```

## 标题语法

使用 `=-=` 开头的行作为标题：

```
=-= 第一章 介绍
这是第一章的内容...

=-= 第二章 详细说明
这是第二章的内容...
```

## 旧版本

旧的 Electron 版本保留在 `legacy-electron/` 目录。
