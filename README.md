# FieldPack

为 PC 游戏 **《Roshutsu & H》/ LilyChan Roshutsu** 制作的 BepInEx 插件。

> 当前版本：**0.9.2.3**  
> 加载器：BepInEx 6（Unity IL2CPP）  
> 仓库只放源代码与说明；编译好的运行包请到本仓库的 **Releases** 下载。

## 这是什么

FieldPack 是一个偏“营地/家里”玩法的扩展包：在尽量不改动原版核心流程的前提下，补充背包与商店交互、鱼缸及居民展示、平底锅三槽料理、手办收藏和一些界面便利功能。

当前源码按功能拆在 `src/FieldPack/`：

- `Inventory.cs`、`FoodUpdate.cs`：背包、食物和商店解锁相关逻辑；
- `Aquarium.cs`、`AquariumDisplay.cs`：鱼缸、鱼的展示与存档；
- `PanCooking.cs`：平底锅三槽料理和食谱图鉴；
- `Core.cs`、`World.cs`、`UI.cs`、`Plugin.cs`：场景/世界对象、界面和插件入口。

## 下载与安装

1. 到 **Releases** 下载最新版本的 `FieldPack-v0.9.2.3-BepInEx.zip`。
2. 确认游戏已经安装与之兼容的 **BepInEx 6（IL2CPP）**。第一次使用 IL2CPP 插件时，BepInEx 生成互操作程序集可能需要等待一会儿。
3. **先备份原生存档**。
4. 把压缩包解压到游戏根目录，合并 `BepInEx` 文件夹；正常路径下应能看到类似：

   ```text
   BepInEx/
   └── plugins/
       └── FieldPack/
           ├── FieldPack.dll
           └── ...
   ```

5. 启动游戏。若没有生效，先退出游戏再启动一次，并查看 `BepInEx/LogOutput.log` 中是否有 FieldPack 的加载记录。

卸载时退出游戏，删除 `BepInEx/plugins/` 下的 FieldPack 文件夹即可；存档是否可继续使用取决于各功能的数据写入方式，操作前仍建议备份。

## 当前版本

**0.9.2.3** 主要修复“快速回家后玻璃柜里的手办变成空白底座”的问题；同时包含 0.9.2.0～0.9.2.2 的平底锅料理、输入范围与鱼缸空手提示修复。

更早版本的变化见 [CHANGELOG.md](CHANGELOG.md)。

## Compatibility / English

FieldPack is a BepInEx 6 (Unity IL2CPP) mod for **Roshutsu & H**. It adds home/field convenience features including aquarium collection and display, three-slot pan cooking, figurine snapshots, and related inventory/shop/UI improvements.

Download the latest `FieldPack-v0.9.2.3-BepInEx.zip` from **Releases**, back up your saves, then extract it into the game root so the files merge with `BepInEx/plugins/FieldPack/`. This repository contains source code only; game binaries and runtime asset packs are not part of the Git history.

## 兼容性与注意

- 仅针对源码当前对应的游戏版本制作。游戏更新后 IL2CPP 方法地址可能变化，需要重新测试。
- 与其他修改背包、商店、场景家具或存档字段的 Mod 同开可能有冲突，建议先单独测试。
- 这是非官方同人 Mod，与游戏原作者及 BepInEx 项目无隶属关系。
- 发布包中如含原版游戏派生资源，请在传播前确认符合当地法律和原版许可；不要上传游戏本体、付费内容或他人的私有素材。
- 本仓库的代码许可证待作者选定后补充；在选定前默认保留所有权利。

## 源码状态

这里是 v0.9.2.3 对应的 C# 源码。`FieldPack.csproj` 引用游戏侧程序集，直接克隆后可阅读代码，但要重新编译需按自己的游戏目录配置引用路径和 BepInEx 6 IL2CPP 生成程序集。仓库不附带这些依赖。
