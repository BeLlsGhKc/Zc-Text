const { app, BrowserWindow, Menu, dialog, ipcMain } = require('electron')
const path = require('path')
const fs = require('fs')

// 禁用硬件加速（可选，减少资源占用）
// app.disableHardwareAcceleration()

let mainWindow
let pendingFiles = [] // 待打开的文件路径列表

// 从命令行参数中提取文件路径
function extractFilePaths(argv) {
  // 过滤掉 Electron 内部参数和选项
  return argv.slice(1).filter(arg => {
    if (!arg || arg.startsWith('-')) return false
    if (arg === '.' || arg === 'index.html' || arg === 'main.js') return false
    // 检查是否是有效的文件路径（至少有扩展名）
    return path.extname(arg) !== '' || fs.existsSync(arg)
  })
}

// 读取文件内容
function readFileSyncSafe(filePath) {
  try {
    const content = fs.readFileSync(filePath, 'utf-8')
    const name = path.basename(filePath)
    return { name, content, path: filePath }
  } catch (err) {
    console.error('读取文件失败:', filePath, err.message)
    return null
  }
}

// 处理待打开的文件
function handlePendingFiles() {
  if (!pendingFiles.length || !mainWindow) return

  const files = pendingFiles
    .map(fp => readFileSyncSafe(fp))
    .filter(Boolean)

  pendingFiles = []

  if (files.length > 0) {
    // 通过 IPC 发送给渲染进程
    mainWindow.webContents.send('open-files-from-command-line', files)
  }
}

// 单实例锁定
const gotTheLock = app.requestSingleInstanceLock()

if (!gotTheLock) {
  // 获取锁失败，说明已有实例在运行，退出
  app.quit()
} else {
  // 第二个实例启动时，聚焦到第一个实例
  app.on('second-instance', (event, argv, workingDirectory) => {
    // 聚焦到主窗口
    if (mainWindow) {
      if (mainWindow.isMinimized()) {
        mainWindow.restore()
      }
      mainWindow.focus()

      // 处理新传入的文件路径
      const filePaths = extractFilePaths(argv)
      if (filePaths.length > 0) {
        const files = filePaths
          .map(fp => readFileSyncSafe(fp))
          .filter(Boolean)

        if (files.length > 0) {
          mainWindow.webContents.send('open-files-from-command-line', files)
        }
      }
    }
  })

  function createWindow() {
    mainWindow = new BrowserWindow({
      width: 1360,
      height: 900,
      minWidth: 900,
      minHeight: 650,
      icon: path.join(__dirname, 'icon.ico'),
      webPreferences: {
        preload: path.join(__dirname, 'preload.js'),
        nodeIntegration: false,
        contextIsolation: true
      },
      // 隐藏默认菜单栏
      autoHideMenuBar: true,
      // 窗口标题
      title: 'Zc-Text',
      // 背景色
      backgroundColor: '#eef3fb'
    })

    // 加载 HTML 文件
    mainWindow.loadFile('index.html')

    // 移除默认菜单
    Menu.setApplicationMenu(null)

    // 窗口关闭时触发
    mainWindow.on('closed', () => {
      mainWindow = null
    })

    // 页面加载完成后处理待打开的文件
    mainWindow.webContents.on('did-finish-load', () => {
      handlePendingFiles()
    })
  }

  // IPC: 打开文件对话框
  ipcMain.handle('open-file', async (event, { filters } = {}) => {
    const { canceled, filePaths } = await dialog.showOpenDialog(mainWindow, {
      properties: ['openFile', 'multiSelections'],
      filters: filters || [
        { name: '所有文件', extensions: ['*'] }
      ]
    })

    if (canceled || !filePaths.length) return { canceled: true }

    try {
      const results = filePaths.map(fp => ({
        name: fp.split(/[/\\]/).pop(),
        content: fs.readFileSync(fp, 'utf-8'),
        path: fp
      }))
      return { canceled: false, files: results }
    } catch (err) {
      return { canceled: true, error: err.message }
    }
  })

  // IPC: 保存文件对话框 + 写入
  ipcMain.handle('save-file', async (event, { defaultName, content }) => {
    const { canceled, filePath } = await dialog.showSaveDialog(mainWindow, {
      defaultPath: defaultName || 'note.html',
      filters: [
        { name: 'HTML 文件', extensions: ['html', 'htm'] },
        { name: '所有文件', extensions: ['*'] }
      ]
    })

    if (canceled || !filePath) return { canceled: true }

    try {
      fs.writeFileSync(filePath, content, 'utf-8')
      return { canceled: false, filePath }
    } catch (err) {
      return { canceled: true, error: err.message }
    }
  })

  // IPC: 直接写回已打开的原文件
  ipcMain.handle('save-existing-file', async (event, { filePath, content }) => {
    if (!filePath) return { canceled: true, error: '缺少文件路径' }

    try {
      fs.writeFileSync(filePath, content, 'utf-8')
      return { canceled: false, filePath }
    } catch (err) {
      return { canceled: true, error: err.message }
    }
  })

  // Electron 完成初始化后创建窗口
  app.whenReady().then(() => {
    // 提取命令行中的文件路径
    pendingFiles = extractFilePaths(process.argv)

    createWindow()

    // macOS: 点击 dock 图标时重新创建窗口
    app.on('activate', () => {
      if (BrowserWindow.getAllWindows().length === 0) {
        createWindow()
      }
    })
  })

  // 所有窗口关闭时退出（macOS 除外）
  app.on('window-all-closed', () => {
    if (process.platform !== 'darwin') {
      app.quit()
    }
  })
}
