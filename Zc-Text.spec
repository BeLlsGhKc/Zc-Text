# -*- mode: python ; coding: utf-8 -*-


a = Analysis(
    ['Code\\Zc-Text_v49.py'],
    pathex=[],
    binaries=[],
    datas=[('ICO/雾蒙蒙宇宙第一美女.ico', 'ICO')],
    hiddenimports=[],
    hookspath=[],
    hooksconfig={},
    runtime_hooks=[],
    excludes=[],
    noarchive=False,
    optimize=0,
)
pyz = PYZ(a.pure)

exe = EXE(
    pyz,
    a.scripts,
    a.binaries,
    a.datas,
    [],
    name='Zc-Text',
    debug=False,
    bootloader_ignore_signals=False,
    strip=False,
    upx=True,
    upx_exclude=[],
    runtime_tmpdir=None,
    console=False,
    disable_windowed_traceback=False,
    argv_emulation=False,
    target_arch=None,
    codesign_identity=None,
    entitlements_file=None,
    icon=['G:\\Bells_info\\Zc-Text\\ICO\\雾蒙蒙宇宙第一美女.ico'],
)
