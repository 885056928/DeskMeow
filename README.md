<p align="center"><img src="Assets/DeskMeow.png" width="116" alt="橘猫趴在窗口上沿"></p>
<h1 align="center">桌喵 DeskMeow</h1>
<p align="center">让桌面，多一点陪伴。</p>
<p align="center">
  <a href="https://github.com/885056928/DeskMeow/releases/latest/download/DeskMeow-Windows.zip"><strong>下载桌喵 · Windows x64（ZIP）</strong></a>
  · <a href="https://github.com/885056928/DeskMeow/releases/latest">版本说明与 SHA-256 校验值</a>
</p>

桌喵是一款面向 Windows 的 3D 桌面宠物。第一位角色枫（Maple）会沿着任务栏散步，也会坐在窗口上摆腿。拖动窗口，她会跟着移动。把窗口最小化，她会跳回任务栏。角色周围的透明区域可以正常点击。

<p align="center"><img src="docs/preview.png" width="680" alt="枫挥手、行走、伸懒腰、被拖起、坐在窗口上和转身的 Unity 渲染预览"></p>

预览使用模拟桌面，展示同一套角色模型在不同动作下的表现。

## 开始使用

1. [下载 Windows x64 运行包](https://github.com/885056928/DeskMeow/releases/latest/download/DeskMeow-Windows.zip)，无需安装 Unity 或 Blender。
2. 完整解压 `DeskMeow-Windows.zip`，打开 `DeskMeow\Windows` 文件夹。
3. 双击 `DeskMeow.exe`，保留同目录的 `DeskMeow_Data` 文件夹和 DLL。

GitHub 的 **Code → Download ZIP** 和 **Source code** 提供源码。使用源码时，请先[构建 Windows 程序](#构建-windows-程序)。

第一次见面，可以先单击枫向她打招呼，再拖住她，把鼠标移到普通窗口的上边缘松开。尽量在窗口上方留出约 250 像素，方便她坐下。

| 操作 | 枫的反应 |
| --- | --- |
| 单击角色或猫耳 | 挥手，点到猫耳时还会抖耳 |
| 快速连点 | 双手抬到铃铛前，继续点击可延长动作 |
| 按住约 0.42 秒 | 闭眼蹭手 |
| 拖到窗口上沿松开 | 坐下、摆腿，跟随窗口移动 |
| 右键 → 走一段 | 转身起步，走到目标位置后收脚回正 |
| 右键 → 跟随鼠标走 | 当指针靠近任务栏并与枫拉开距离时，她会走近。默认关闭 |
| 静置约 90 秒 | 打盹 |

右键菜单还可以调整角色大小、伸懒腰、转圈、跳到其他窗口、开关闲时散步和跳跃。选择「退出桌喵 DeskMeow」关闭程序。

## 构建 Windows 程序

使用 Windows x64、Unity 6000.7.1f1 和 Direct3D 11。工程已包含 FBX 和纹理，只有修改模型时才需要 Blender 5.3.1。

```powershell
git clone https://github.com/885056928/DeskMeow.git
cd DeskMeow
```

在 Unity Hub 中添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的工程根目录。打开 [DeskMeow.unity](Assets/DeskMeow.unity) 可预览待机和视线。透明窗口、拖放和窗口跟随需要在 Windows 独立程序中体验。

**构建前请另存手动编辑过的场景。** 构建脚本会根据角色资源重新生成主场景。关闭 Unity 编辑器和正在运行的桌喵，在工程根目录执行以下 PowerShell 命令。如果 Unity 装在其他位置，请调整第一行。

```powershell
$ed = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$build = Start-Process $ed -ArgumentList "-batchmode -nographics -quit -projectPath `"$PWD`" -executeMethod BuildDeskMeow.Create -logFile `"$PWD\build.log`"" -Wait -PassThru
if ($build.ExitCode -ne 0) { throw '构建失败，请查看 build.log' }
Start-Process .\Windows\DeskMeow.exe
```

## 模型和动作

| 文件 | 用途 |
| --- | --- |
| [Maple.blend](Art/Maple.blend) · [Model.py](Art/Model.py) | 枫的模型、63 根骨骼、内嵌纹理和坐姿形态键。重跑脚本会覆盖同名模型及 FBX |
| [Maple.cs](Assets/Maple.cs) · [Walk.cs](Assets/Walk.cs) | 表情、动作混合、落脚点及腿部反向运动学 |
| [Dynamics.cs](Assets/Dynamics.cs) · [Contact.cs](Assets/Contact.cs) · [Maple.shader](Assets/Maple.shader) | 发梢和裙摆回弹、手指与手臂控制、蒙皮后的碰撞修正 |
| [Pet.cs](Assets/Pet.cs) · [Desktop.cs](Assets/Desktop.cs) | 鼠标交互、透明窗口、窗口停靠与跟随 |
| [BuildDeskMeow.cs](Assets/Editor/BuildDeskMeow.cs) | 生成主场景、设置图标并构建 Windows 程序 |
| [PNG](Assets/DeskMeow.png) · [ICO](DeskMeow.ico) | 桌喵应用图标及 Windows 多尺寸图标 |

## 验证和预览

关闭桌喵后可运行桌面自检。测试会创建临时窗口，检查透明区域点击穿透、拖放停靠、窗口跟随、回落、挥手、行走时支撑脚的位置、发梢和裙摆的响应，以及护铃时的双手间距。

```powershell
$test = Start-Process .\Windows\DeskMeow.exe -ArgumentList "-check -logFile `"$PWD\check.log`"" -Wait -PassThru
if ($test.ExitCode -ne 0) { throw '自检失败，请查看 check.log' }
```

- `-batchmode -poses` 导出不同角度和动作的姿势图。
- `-batchmode -movie` 按 60 FPS 导出 1,512 帧 PNG。输出目录为 Unity 临时缓存中的 `DeskMeowDemo`，可在日志中查找 `Movie path`。

## 已知限制

头发和裙摆采用弹簧骨骼及 11 个胶囊体进行局部避让。部分修正只在 Unity 渲染时生效。快速转身、手指靠近发梢或缎带贴近裙褶时仍可能穿模。多显示器混合缩放和复杂窗口遮挡尚未全面验证。
