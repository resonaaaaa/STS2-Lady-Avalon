# Lady Avalon · 阿瓦隆女士

《杀戮尖塔 2》的非营利角色模组。阿瓦隆女士拥有独立卡池、专属遗物和药水。塑造强化入梦的牌，苏醒后可兑现追加伤害或格挡。敌人完成攻击后会受到噩梦反噬，手牌中的花瓣则可以通过落花转化为收益。

## 安装

1. 当前源码适配 **Slay the Spire 2 v0.115.0**，依赖 [**RitsuLib 0.6.21**](https://github.com/BAKAOLC/STS2-RitsuLib/releases/tag/v0.6.21)。使用预编译安装包时，以对应 Release 标注的游戏与依赖版本为准。
2. 从 [Releases](https://github.com/resonaaaaa/STS2-Lady-Avalon/releases) 下载安装包，将解压得到的 `LadyAvalon` 文件夹放入游戏安装目录的 `mods` 下。
3. 从 Steam 启动游戏，启用模组，然后在角色选择界面选择阿瓦隆女士。

## 从源码构建

需要 .NET 9 或支持 `net9.0` 的更新版 SDK，以及 Godot 4.5.1 Mono。在项目根目录创建本地 `local.props`，将示例中的安装路径替换成你自己的路径。

```xml
<Project>
  <PropertyGroup>
    <Sts2Dir>C:\Games\Slay the Spire 2</Sts2Dir>
    <Sts2DataDir>$(Sts2Dir)\data_sts2_windows_x86_64</Sts2DataDir>
    <RitsuLibAutoCopy>false</RitsuLibAutoCopy>
  </PropertyGroup>
</Project>
```

```powershell
dotnet build LadyAvalon.csproj -c Debug -p:CopyModOnBuild=false
dotnet run --project tests/DreamCardTests/DreamCardTests.csproj
```

源码仓库提供 C# 实现、中英本地化和构建配置。游戏运行还需要 Release 安装包内的 `LadyAvalon.pck`，其中包含正式贴图和场景资源。将自行编译的 DLL 配合版本匹配的 PCK 和模组清单使用。

## 创作与授权

本项目为非营利、非官方的同人二次创作。项目开发与部分美术制作使用了生成式 AI 辅助。角色形象源自 [《Fate/Grand Order》的阿瓦隆女士](https://webview.fate-go.us/webview/summon/20250331_lilim_harlot_dWG6FT_2_header.html)，相关权利归 TYPE-MOON / FGO PROJECT 及各自权利人所有。《杀戮尖塔 2》及其原作素材归 Mega Crit 及各自权利人所有。

项目可授权的原创代码采用 [MIT License](LICENSE)。角色形象、美术和第三方内容的权利由各自权利人保留。
