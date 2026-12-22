# Build guide · 制作工程复现

Use PowerShell 7 on Windows. Run the commands from the repository root. Clone to a short writable path. Building the mod requires Unreal Engine 4.27 and the C++ tools for that engine. FFmpeg is required for PNG export and custom audio packaging.

## Animation · 动画

```powershell
./Animation/Render.ps1 -Output ./Build/Frames
```

Choose an output folder that does not exist. The renderer writes 78 transparent PNG frames at 1280 × 1152. Preview at 40 fps. The game build generates its own atlases from the same renderer.

使用新的输出目录。Explosion.cs 程序化生成 78 帧透明图，按每秒 40 帧播放。打包自动生成云帽、云柱与地面尘浪图集，无需预先导出 PNG。

## Audio · 音频

Install Python 3.12 and Node.js 24 on PATH. Double-click Audio/Rebuild.cmd or run the following commands. The first run needs network access for Python dependencies.

```powershell
python -m venv Audio/.venv
./Audio/.venv/Scripts/python.exe -m pip install -r Audio/requirements.txt
./Audio/.venv/Scripts/python.exe Audio/rebuild.py
```

Open Audio/NuclearBlast.rpp in REAPER after verification. Keep all four tracks aligned at unity gain. Impact, Attack and Warmth are differences added to StereoBase. The reference mix is [NuclearBlast.wav](Audio/NuclearBlast.wav). Existing edits are preserved. For sound design, run the synthesis stages in a separate working directory. The rebuild command only installs tracks matching the original hashes.

安装 Python 3.12 和 Node.js 24，双击 Audio/Rebuild.cmd。首次运行需联网安装依赖。看到五行 MATCH 后再打开 REAPER 工程。第一轨是基础音效，后三轨是差值，保持同一起点和单位增益。脚本只补齐校验通过的缺失分轨。原始音频可直接用于打包。

## Mod · 模组

```powershell
./Build.ps1
./Build.ps1 -CustomSound
```

The first command uses the game's original sound. The second builds the optional edition. Set -Engine to the full path of your UE 4.27 Engine directory if needed. The packaged file is under Build/Packages in a timestamped folder. Install one Pak at a time. The editor project is only used for authoring these effects. No extracted game assets are required.

第一条命令保留游戏原声，第二条生成自制音效版。引擎安装在其他位置时，传入 -Engine 指定 UE 4.27 的 Engine 目录。成品在 Build/Packages 的对应时间目录中，两个包只选其一。
