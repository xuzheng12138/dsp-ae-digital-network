# AE 数字网络 · 戴森球计划 MOD

《戴森球计划》单人模组，灵感来自 Applied Energistics 2。放下控制器和盘柜，范围内的机器会自动接入网络，按库存上限持续生产，不用铺传送带，也不用插分拣器。

**[⬇ 下载最新版](https://github.com/xuzheng12138/dsp-ae-digital-network/releases/latest)** · [安装教程](#安装教程) · [快速上手](#快速上手) · [数值限制](#数值限制) · [English guide](docs/GUIDE.en.md)

![AE 数字网络](docs/img/title.jpg)

| F7 终端 | 十款原创模型 |
|---|---|
| ![终端](docs/img/terminal.jpg) | ![模型](docs/img/models.jpg) |

## 功能

- **机器自动接入**：采矿机、熔炉、制造台、精炼厂、化工厂、对撞机、分馏塔和研究站，只要在范围内、没接传送带或分拣器，就会自己取料、入库。
- **库存上限**：每种物品做到上限就停，取走后自动补。也可以临时加做，中间产物一起安排。
- **四级控制器**：覆盖 40 m / 80 m / 140 m / 整颗星球，逐级解锁发电供料、自动喷涂、太阳帆与火箭供应。
- **四级盘柜**：4K / 32K / 256K / 1M。
- **F7 终端**：库存、生产、产能、设备四个页面。
- **合成器和建造栏**直接使用网络库存。
- **每颗星球一个网络**，研究“星际互联”后自动合并。

机器照常耗电，按原版速度生产，网络不会凭空产生物品。

## 安装教程

> **先备份存档。** 存档在 `文档\Dyson Sphere Program\Save`，每个存档有 `.dsv` 和 `.moddsv` 两个文件，要一起备份。用 AE 保存过的存档，之后要一直带着 AE 才能正常读取。

### 前置 MOD

| MOD | 最低版本 |
|---|---|
| [BepInEx](https://thunderstore.io/c/dyson-sphere-program/p/xiaoye97/BepInEx/) | 5.4.17 |
| [LDBTool](https://thunderstore.io/c/dyson-sphere-program/p/xiaoye97/LDBTool/) | 3.0.3 |
| [CommonAPI](https://thunderstore.io/c/dyson-sphere-program/p/CommonAPI/CommonAPI/) | 1.6.7 |
| [DSPModSave](https://thunderstore.io/c/dyson-sphere-program/p/CommonAPI/DSPModSave/) | 1.2.2 |

### 方法一：用 r2modman 导入（推荐）

1. 安装 [r2modman](https://github.com/ebkr/r2modmanPlus/releases/latest)，打开后选择 **Dyson Sphere Program**，新建一个档案（Profile）。
2. 在左侧 **在线（Online）** 页搜索 `CommonAPI` 并安装，按提示连同依赖一起装上。装完确认上表四个都在，版本不低于表中数字。
3. 从 [Releases](https://github.com/xuzheng12138/dsp-ae-digital-network/releases/latest) 下载 `Local-AE-x.y.z.zip`。**不要解压**，也不要下载 Source code，那是源码。
4. 打开 **设置（Settings）**，搜索“导入本地模组”（Import local mod）并点击，点 **选择文件（Select file）**，选中刚下载的 zip。
5. 名称和版本会自动填好。作者填 `Local`，以后每次更新都填一样的，新版才会覆盖旧版。点 **导入本地模组（Import local mod）**。
6. 点左上角 **启动模组（Start modded）** 进入游戏。

### 方法二：手动安装

1. 下载四个前置的 zip（Thunderstore 页面上的 Manual Download）。
2. 把 BepInEx 包里 `BepInExPack` 文件夹**里面的内容**解压到游戏根目录，也就是 `DSPGAME.exe` 所在的文件夹。
3. 其余文件按下面的位置放好：

```text
Dyson Sphere Program\
├─ DSPGAME.exe
├─ winhttp.dll、doorstop_config.ini      ← BepInEx
└─ BepInEx\
   ├─ core\                              ← BepInEx
   ├─ patchers\CommonAPI\                ← CommonAPI 包里 patchers 的内容
   └─ plugins\
      ├─ CommonAPI\                      ← CommonAPI 包里 plugins 的内容（CommonAPI.dll 和 commonapi 要在一起）
      ├─ LDBTool\LDBTool.dll
      ├─ DSPModSave\DSPModSave.dll
      └─ Local-AE\AE.dll                 ← AE 包里 plugins\Local-AE
```

4. 正常启动游戏。

### 确认装好了

进入游戏按 **T** 打开科技树，能看到“AE · 数字网络”就说明装好了。

### 更新

备份存档并退出游戏，再用同样的方法导入新版。手动安装的，直接覆盖 `AE.dll`。

### 遇到问题

| 现象 | 处理 |
|---|---|
| 科技树里没有 AE | 确认是用“启动模组”进的游戏，并且四个前置都已启用 |
| 提示检测到冲突的模组 | 其他全局自动搬运模组会让 AE 停用，请只保留一个 |
| 提示“存档无法读取” | **不要保存**。退出游戏，恢复备份的两个存档文件，再检查 AE 版本 |
| 日志里有 `Common API Nebula Compatibility` 报错 | 那是 CommonAPI 的联机兼容组件，单机可以忽略 |
| 其他情况 | 在 [Issues](https://github.com/xuzheng12138/dsp-ae-digital-network/issues) 说明现象，附上 `BepInEx\LogOutput.log` |

## 快速上手

1. 按 **T** 研究“数字网络”（前置是“电磁矩阵”），解锁控制器 I 和 4K 盘柜。
2. 在合成器的“AE”页制作这两样。控制器放在有电的地方，盘柜放在同一颗星球的任意位置。
3. 按 **F7** 打开终端，点“一键存入”。网络还没建好时，这里会显示分步引导。
4. 研究“自动采集”和“自动加工”，在范围内放矿机、熔炉和制造台，设好配方，只接电。大约两秒后它们会出现在“生产”页。

机器没有接入时，看终端的“设备”页，那里会写明原因。**F7** 和 **F8**（选中鼠标指向的建筑）可以在配置文件 `local.ae.factory.network.cfg` 里修改。

完整的数值、科技和材料表见 [English guide](docs/GUIDE.en.md)。

## 数值限制

以下为 0.13.0 的数值。

**仓库**

| 项目 | 限制 |
|---|---|
| 盘柜容量 | 4K：4,096 件；32K：32,768 件；256K：262,144 件；1M：1,048,576 件。所有物品共用，多个盘柜累加 |
| 一个网络的 AE 建筑 | 1,024 个，含控制器、盘柜、接入点和传输接口。多星球合并后可能超过，超过 4,096 个会无法读档 |
| 一个网络的总库存 | 10 亿件。**超过后存档将无法读取** |
| 单种物品库存 | 没有单独限制，受总库存约束。全部喷满最高级增产剂时约 5.37 亿件，超过后 AE 会暂停 |

**生产**

| 项目 | 限制 |
|---|---|
| 每种物品的库存上限 | 默认 400，最高可调到 100,000。不限制手动存入 |
| 副产物 | 达到自身上限的 2 倍时，机器停工 |
| 加做 | 每种物品最多 1,000,000 件，同时最多 64 项 |
| 接入的机器数量 | 不限 |

库存上限把机器里正在做的和已备好原料的也算在内。同一种产物的机器很多时，请把上限调到“机器台数 × 5 × 每次产量”以上，否则一部分机器会拿不到原料。

**运输**（默认每 0.2 秒结算一次）

| 项目 | 限制 |
|---|---|
| 物流塔 | 每个槽位每次 400 件，约 12 万件/分钟 |
| 传输接口 | 每个每次 400 件，约 12 万件/分钟 |
| 放进盘柜格子的物品入网 | 每个盘柜每次 200 件，约 6 万件/分钟 |
| 背包自动补货 | 每种物品每 0.5 秒最多 400 件，保底数量最高 100,000 |

自动入库还受该物品的库存上限约束，上限太低时达不到表中的速度。

## 兼容性

- 只支持单机，游戏内界面为简体中文。
- 0.13.0 在游戏版本 0.10.35.29659 上，用只装四个前置的全新环境测试过：能正常加载、开新档、解锁科技和存档。
- 占用的 ID：物品 10940–10952、配方 410–422、模型 724–733、科技 1760–1771。和占用相同 ID 的模组会冲突。

## 从源码构建

需要 Windows、已安装的游戏，以及装好四个前置的 r2modman 档案。编译器用系统自带的 .NET Framework `csc.exe`。

```powershell
.\build.ps1 -GameDir '<游戏目录>' -Profile '<r2modman 档案目录>'   # 编译并运行全部检查
.\pack.ps1                                                          # 打包到 release
```

代码结构见 [ARCHITECTURE.md](docs/ARCHITECTURE.md)，更新记录见 [CHANGELOG.md](docs/CHANGELOG.md)。

## 说明

代码、图标、3D 模型和宣传片都由 AI 制作。源码公开供查看和学习，目前没有指定开源许可证。本模组为玩家自制，与游戏开发商无关。
