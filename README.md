# 共振风暴 (RESONANCE STORM)

> **Quantum Wave Physics · Tactical Roguelike & Outer-Space Campaign**  
> 基于 **Unity 6 (`6000.2.9f1`) + URP (`17.2.0`)** 打造的像素科幻物理连锁肉鸽与 25 关外太空战役游戏。

---

## 核心特色

- **物理波纹连锁与相长干涉**
  - **左键 / 触屏点击**：发射相位脉冲波纹（或装备形态改造主武器：高频碎波器、相位激光炮、内吸奇点发生器、方波矩阵、双点弦波、轨道回旋镖）。
  - **右键 / 右下角信标钮**：布设【引力奇点信标】，先聚怪拉拢再由下一道波纹触发超载引爆。
  - **双波干涉（`RESONANCE!`）& 三重谐波过载（`OVERDRIVE! x5`）**：两道波纹相交触发相长干涉冲击波，连击与黑洞引爆可实时回复 `PULSE` 脉冲次数。
- **两大游戏模式**
  1. **肉鸽无尽模式（Roguelike & Endless）**：多流派 29+ 芯片与双满级合成传奇神器、商店《薛定谔超频仪》、奇点解码器轮盘、多阶段反应堆 Boss、跨局永久强化与大坍缩遗产蓝图。
  2. **外太空星域战役（5 大星域 · 25 关）**：含 5 章开场漫画分镜、老船长巴尼渐进式障碍教学、多款特色小游戏（1-3 量子保龄球、2-3 薛定谔盲盒阵、3-3 芯片传送带、4-3 纯引力碰撞、5-3 三神器全开）、5 位扳机社像素风美少女 Boss（卡琳 / 米拉 / 薇薇安 / 双子星 / 克罗诺斯）及战后二选一调频收容。
- **重型舰桥像素工业 UI & CRT 显示器**
  - 全套生成像素风重型钛钢控制台外壳、内嵌 CRT 战术通讯显示器（曲面玻璃反光 + 动态扫描光带 + 表情切态 Glitch + 打字机联动跳动）、两段式 CRT 弹窗展开与单通道互斥大横幅。
- **PC & Android 双端适配**
  - 支持 PC 键鼠操作与 Android 触屏/单手信标切换、移动端高帧率渲染优化。

---

## 操作说明

| 操作 | 功能 |
| :--- | :--- |
| **鼠标左键 / 触屏点击** | 发射当前主武器波纹（激光/弦波支持按住拖拽瞄准） |
| **鼠标右键 / 右下角 `◎ 引力信标`** | 布设引力奇点信标，拉拢周围节点等待引爆 |
| **数字键 `[1]` / `[2]`** | 使用一次性调谐指令卡 |
| **`ESC`** | 打开暂停菜单 / 返回主界面 |

---

## 开发环境与目录结构

- **Unity 版本**：`Unity 6000.2.9f1` (URP `17.2.0`)
- **核心代码与资源目录**：
  - `Assets/ResonanceStorm/Scripts/Core/` — 核心循环（`GameManager`、`GameBootstrap`、`MetaUpgradeManager`）
  - `Assets/ResonanceStorm/Scripts/Waves/` — 波纹、激光、方波、双点弦波与回旋镖物理系统
  - `Assets/ResonanceStorm/Scripts/Nodes/` — 节点、障碍物与多阶段反应堆 Boss 控制器
  - `Assets/ResonanceStorm/Scripts/Mods/` — 芯片池、升星与神器进化系统
  - `Assets/ResonanceStorm/Scripts/Campaign/` — 5 星域 25 关战役数据、关卡管理、星图与 CRT 通讯系统
  - `Assets/ResonanceStorm/Scripts/UI/` — 舰桥控制台 HUD、开始界面、商店、图鉴与通用 CRT 动效库
  - `Assets/ResonanceStorm/Resources/Art/` — 像素风 Boss 差分立绘、漫画分镜、重型机械外壳与硬件按钮资产
  - `Assets/ResonanceStorm/Shaders/` — 动态流体星云背景、示波器、引力坍缩与波纹着色器
