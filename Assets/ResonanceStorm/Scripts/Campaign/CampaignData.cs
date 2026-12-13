using System;
using UnityEngine;

namespace ResonanceStorm
{
    public enum CampaignBossId
    {
        None = 0,
        Carina = 1,   // 1-5: 轨道防卫官卡琳
        Mira = 2,     // 2-5: 镜面实验室首席米拉
        Vivian = 3,   // 3-5: 视界观测官薇薇安
        Twins = 4,    // 4-5: 双子星 · 阿尔法 & 贝塔
        Chronos = 5   // 5-5: 观测站总主脑克罗诺斯
    }

    public enum BossPortraitState
    {
        IdleArrogant, // 满血/开战：冷笑、抱臂
        AlertTense,   // 破 1 层盾：神色微变、操作终端
        LockSmug,     // 频率锁死/超压：得意洋洋、暗紫绝缘
        BrokenBlush   // 护盾全破/反制破防：目镜裂纹、红晕震惊
    }

    public enum CampaignEnvModifier
    {
        None = 0,
        MinigameOneShotBowling, // 1-3: 1发量子保龄球
        DebrisBelt,             // 1-4: 每次点击顺时针公转 15°
        EclipseDark,            // 2-1/2-2: 日蚀暗视野
        MinigameSchrodinger,    // 2-3: 薛定谔盲盒阵
        GravityCurrent,         // 3-1/3-2: 引力潮汐/孤岛断层
        MinigameConveyor,       // 3-3: 自动芯片传送带
        IonFog,                 // 4-1/4-2: 离子浓雾/太空反光镜
        MinigameBeaconOnly,     // 4-3: 禁左键·纯引力信标碰撞
        SingularityPull,        // 5-1/5-2/5-4: 向心引力/全护盾混合/真空热寂
        MinigameAllStar         // 5-3: 全明星神装传送带
    }

    [Serializable]
    public struct CampaignLevelDef
    {
        public int LevelIndex;       // 1..25
        public int Sector;           // 1..5
        public int Stage;            // 1..5
        public string Code;          // "1-1" .. "5-5"
        public string Title;
        public string Subtitle;
        public CampaignEnvModifier Modifier;
        public int InitialPulses;
        public bool EnableRecharge;
        public bool AllowRightClickBeacon;
        public bool IsMinigame;
        public bool IsBossLevel;
        public CampaignBossId BossId;
        public BossArchetype BossArchetype;
        public int BossLayers;
        public double BossLayerHP;
        public int RewardCoins;
        public string RewardUnlockNote;
    }

    public struct BossDossier
    {
        public CampaignBossId Id;
        public string Name;
        public string Role;
        public string ResourcePrefix; // "Art/boss_carina_"
        public Color AccentColor;
        public string IntroBark;
        public string AlertBark;
        public string LockBark;
        public string BrokenBark;
        public string WagerPrompt;
        public string PostPrompt;
        public string ChoiceAText;
        public string ChoiceASuccess;
        public string ChoiceARecruitReward;
        public string ChoiceBText;
        public string BadEndTitle;
        public string BadEndDesc;
    }

    /// <summary>
    /// Persistent Campaign progression, recruited Boss companions, and Chapter 3 Singularity Identity Twist state.
    /// </summary>
    public static class CampaignProgress
    {
        private const string HighestClearedKey = "RS_Camp_HighestCleared_v1";
        private const string IntroSeenKey      = "RS_Camp_ComicIntroSeen_v2";
        private const string RecruitedPrefix   = "RS_Camp_Recruit_v1_";
        private const string TwistSeenKey      = "RS_Camp_Ch3Twist_v1";

        public static event Action OnCampaignProgressChanged;

        public static int HighestClearedLevel
        {
            get => PlayerPrefs.GetInt(HighestClearedKey, 0);
            private set
            {
                PlayerPrefs.SetInt(HighestClearedKey, Mathf.Clamp(value, 0, 25));
                PlayerPrefs.Save();
                OnCampaignProgressChanged?.Invoke();
            }
        }

        public static bool HasSeenOpeningIntro
        {
            get => PlayerPrefs.GetInt(IntroSeenKey, 0) == 1;
            set { PlayerPrefs.SetInt(IntroSeenKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>True once Chapter 3 (3-5 Vivian) is cleared: player awakens as Singularity Zero (Dark-Gold primary wave +10% radius)!</summary>
        public static bool IsSingularityAwakened
        {
            get => PlayerPrefs.GetInt(TwistSeenKey, 0) == 1 || HighestClearedLevel >= 15;
            set { PlayerPrefs.SetInt(TwistSeenKey, value ? 1 : 0); PlayerPrefs.Save(); OnCampaignProgressChanged?.Invoke(); }
        }

        public static bool IsLevelUnlocked(int levelIndex) => levelIndex <= HighestClearedLevel + 1;
        public static bool IsLevelCleared(int levelIndex) => levelIndex <= HighestClearedLevel;

        public static void MarkLevelCleared(int levelIndex)
        {
            if (levelIndex > HighestClearedLevel)
                HighestClearedLevel = levelIndex;
        }

        public static bool IsBossRecruited(CampaignBossId id)
        {
            if (id == CampaignBossId.None) return false;
            return PlayerPrefs.GetInt(RecruitedPrefix + (int)id, 0) == 1;
        }

        public static void RecruitBoss(CampaignBossId id)
        {
            if (id == CampaignBossId.None) return;
            PlayerPrefs.SetInt(RecruitedPrefix + (int)id, 1);
            PlayerPrefs.Save();

            // Recruiting Bosses also unlocks corresponding Advanced Main Weapons!
            if (id == CampaignBossId.Carina) WeaponUnlockManager.TryUnlock("square_matrix");
            else if (id == CampaignBossId.Mira) WeaponUnlockManager.TryUnlock("chord_tether");
            else if (id == CampaignBossId.Vivian) WeaponUnlockManager.TryUnlock("orbital_boomerang");

            OnCampaignProgressChanged?.Invoke();
        }
    }

    public struct NpcGuideStep
    {
        public string Badge;
        public string Text;
        public string IconKey; // "normal", "prism", "amp", "singularity", "aegis", "vault", "schrodinger", "nullifier", "chip", "boss"
    }

    public struct ComicPanelDef
    {
        public string ResourcePath;
        public string Caption;
    }

    /// <summary>
    /// Full v6.0 5-Sector / 25-Level Campaign Catalog + 5 Helltaker-style Boss Dossiers & Scripts.
    /// </summary>
    public static class CampaignCatalog
    {
        public static readonly ComicPanelDef[] OpeningComicPanels =
        {
            new ComicPanelDef { ResourcePath = "Art/comic_intro_0", Caption = "【第 1 章 · 01/04】 柯伊伯带 07 号观测站突发真空相变泄漏，外围星域全面失控。" },
            new ComicPanelDef { ResourcePath = "Art/comic_intro_1", Caption = "【第 1 章 · 02/04】 五位星域防卫官紧急锁死了全部防御阵列，主脑下达强制隔离令。" },
            new ComicPanelDef { ResourcePath = "Art/comic_intro_2", Caption = "【第 1 章 · 03/04】 隔离舱内的调频终端重新上线——唯有相位脉冲能击穿封锁。" },
            new ComicPanelDef { ResourcePath = "Art/comic_intro_3", Caption = "【第 1 章 · 04/04】 调频员，校准你的第一道波纹，打通前往奇点核心的航道！" }
        };

        public static ComicPanelDef[] GetChapterComicPanels(int sector)
        {
            switch (sector)
            {
                case 2:
                    return new[]
                    {
                        new ComicPanelDef { ResourcePath = "Art/comic_ch2", Caption = "【第 2 章 · 暗物质日蚀】 突破外围防线后，整片镜面实验区坠入诡异的暗物质日蚀之中。" },
                        new ComicPanelDef { ResourcePath = "Art/comic_ch2", Caption = "【第 2 章 · 02/02】 实验室首席【米拉】启动了反相中和雷与全息镜阵——小心控制你的波动！" }
                    };
                case 3:
                    return new[]
                    {
                        new ComicPanelDef { ResourcePath = "Art/comic_ch3", Caption = "【第 3 章 · 引力潮汐】 前方星域已被巨型吸积盘黑洞扭曲，所有星体正顺着引力洋流高速公转。" },
                        new ComicPanelDef { ResourcePath = "Art/comic_ch3", Caption = "【第 3 章 · 02/02】 视界观测官【薇薇安】在深渊中央等候着你……而你的脑电波，似乎正在与奇点共鸣。" }
                    };
                case 4:
                    return new[]
                    {
                        new ComicPanelDef { ResourcePath = "Art/comic_ch4", Caption = "【第 4 章 · 电磁迷雾】 真相揭晓——你正是被囚禁在观测舱里的【零号奇点本体】！暗金主波已彻底觉醒！" },
                        new ComicPanelDef { ResourcePath = "Art/comic_ch4", Caption = "【第 4 章 · 02/02】 暴走脉冲撕裂了离子浓雾，双子星防卫机娘【阿尔法 & 贝塔】紧急升空拦截！" }
                    };
                case 5:
                    return new[]
                    {
                        new ComicPanelDef { ResourcePath = "Art/comic_ch5", Caption = "【终章 · 奇点视界】 穿过四道星域防线，07 号观测站的核心戴森环就在眼前轰鸣运转。" },
                        new ComicPanelDef { ResourcePath = "Art/comic_ch5", Caption = "【终章 · 02/02】 总主脑【克罗诺斯】已启动终局格式化协议——用最终的大坍缩，把风暴折叠进你的核心！" }
                    };
                default:
                    return OpeningComicPanels;
            }
        }

        /// <summary>
        /// Wacky Crazy-Dave-style Old Space Captain (老船长 · 巴尼) briefings triggered BEFORE stages introducing new mechanics or obstacles!
        /// </summary>
        public static NpcGuideStep[] GetNpcBriefingSteps(int levelIndex)
        {
            switch (levelIndex)
            {
                case 1: // 1-1: Basic tap wave + Prism chain
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 歪戴铁锅帽",
                            Text = "喂！醒醒啊菜鸟！我的量子烤面包机——哦不，主脉冲炮终于修好了！随便点哪儿都能炸出一圈青波，先把这些白点子全崩了！",
                            IconKey = "normal"
                        },
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 连锁秘诀",
                            Text = "看见左右那两颗转得像风车一样的青色【双星棱镜】没？打中它会再弹出一道波，嘣嘣嘣连着炸！信我，比烤玉米还解压！",
                            IconKey = "prism"
                        }
                    };

                case 2: // 1-2: First Black Hole + Right-Click Gravity Beacon
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 紫色大胃王",
                            Text = "Whoa！前面那两坨紫黑的【黑洞】可贪吃了，单道波打上去直接被它吞掉！得靠棱镜或连点来个【双波左右夹击】才能把它撑爆！",
                            IconKey = "singularity"
                        },
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 掏出引力信标",
                            Text = "接好我的祖传【右键 / 右下角信标钮】！点一下扔个引力信标把杂鱼吸成一坨，再用波纹一锅端——我上次热太空披萨就是这么干的！",
                            IconKey = "beacon"
                        }
                    };

                case 3: // 1-3: First Minigame + Mod Chips intro
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 量子保龄球！",
                            Text = "嘿嘿！我把仓库里压箱底的保龄球阵搬出来了，还偷偷给你插上了《超导丝绸》和《量子纠缠》两张猛货芯片！",
                            IconKey = "chip"
                        },
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 一发入魂",
                            Text = "注意咯，全关就给 1 发脉冲！瞄准最左边那颗尖头棱镜点一下，剩下的交给物理定律和我的幸运扳手！（打歪了随便重来！）",
                            IconKey = "prism"
                        }
                    };

                case 4: // 1-4: Orbital Rotation + Acoustic Amplifier Ring
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 晕船预警",
                            Text = "哎呀妈呀，这片碎片带会转圈！你每发射一发脉冲，场上这些家伙就顺时针溜 15°，出手前可得算好提前量！",
                            IconKey = "amp"
                        },
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 黄金加倍环",
                            Text = "先去敲金橙色的【声学谐振环】！敲响了倍率蹭蹭往上涨，再去炸黑洞，那分数能把仪表盘直接崩飞！",
                            IconKey = "amp"
                        }
                    };

                case 5: // 1-5: First Boss (Carina) + 6-Sensor Adaptive Armor & Absorb Buoys
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 凶丫头堵门",
                            Text = "坏了！轨道防卫官【卡琳】把路口堵死了！引爆周围小怪会自动射激光轰她的护盾，别撞在她外围转悠的那两块铁挡板上！",
                            IconKey = "boss"
                        },
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 拉电闸秘籍",
                            Text = "盯紧右上角 6 颗灯！6 发之内没破盾她就会耍赖锁死免疫——要是锁死了，直接打掉左上和右下两颗紫色【吸波浮标】拉她电闸！",
                            IconKey = "nullifier"
                        }
                    };

                case 6: // 2-1: Nullifier Mine & Eclipse
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 别踩红雷",
                            Text = "这片暗区飘着红色的【反相中和雷】，波纹一碰它就哑火！绕着点打，或者用棱镜折射从背后偷袭！",
                            IconKey = "nullifier"
                        }
                    };

                case 8: // 2-3: Schrödinger Box
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 太空盲盒！",
                            Text = "哈哈，这堆一闪一闪的【薛定谔黑匣】可刺激了：闪金光时炸它倍率翻倍还喷 4 道波；闪红光时它会吃波但赔你 4 块钱！看准再拍！",
                            IconKey = "schrodinger"
                        }
                    };

                case 9: // 2-4: Aegis Core & Harmonic Vault
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 硬壳铁罐头",
                            Text = "绿壳的【护盾核】得敲两下；紫金色的【充能罐】前两下光吃不吐，第三下喂饱了直接炸出双倍倍率和 +1 脉冲，香得很！",
                            IconKey = "vault"
                        }
                    };

                case 11: // 3-1: Gravity Tidal Current
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 引力洋流带",
                            Text = "抓紧扶手！第三星域的引力潮汐会让全场星体顺时针缓缓漂流！别急着乱拍，等洋流把棱镜和黑洞凑到一块儿再一发端掉！",
                            IconKey = "singularity"
                        }
                    };

                case 12: // 3-2: Space Island Chasms
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 三座太空孤岛",
                            Text = "瞧见没？星体被扯成了三座孤岛，中间空荡荡的地方还蹲着颗红雷！用【右键引力信标】把孤岛往一块儿拽，或者借棱镜跨海接力！",
                            IconKey = "beacon"
                        }
                    };

                case 13: // 3-3: Chip Conveyor Belt Minigame
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 传送带狂欢！",
                            Text = "嘿嘿！我顺手从军备传送带上截了三张高阶猛卡：《方波矩阵》+《回声壁》+《驻波放大器》！往中间拍一发，看方波撞墙满屏反弹炸烟花！",
                            IconKey = "chip"
                        }
                    };

                case 14: // 3-4: Threshold Damping Shield
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 阻尼阈值盾",
                            Text = "右边那几颗套着青色【阻尼护甲环】的硬骨头傲气得很，低倍率小波打上去直接弹飞！先炸左边那片金橙色谐振环把倍率叠到 x10 以上，再去右边一发砸穿！",
                            IconKey = "aegis"
                        }
                    };

                case 15: // 3-5: Boss Vivian + Singularity Zero Foreshadowing
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 视界女魔头",
                            Text = "视界观测官【薇薇安】亲自堵门了！她有三层双子超新星护盾外加引力潮汐……等等，你的脑电波读数怎么跟黑洞核心一模一样？！先打赢她再说！",
                            IconKey = "boss"
                        }
                    };

                case 16: // 4-1: Singularity Zero Awakening
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 铁锅震飞！",
                            Text = "我的老天爷……原来你小子才是零号奇点本体？！难怪烤面包机老跳闸！你的主波变成暗金色而且变大了 10%，去大闹一场吧！",
                            IconKey = "singularity"
                        }
                    };

                case 17: // 4-2: Space Mirror Walls
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 太空反光镜壁",
                            Text = "这片迷雾区的四面墙全镀了反光镜！我已经给你接上了《回声壁》，别往正中央红雷上撞，直接朝四壁开火让波纹反弹绕后包抄！",
                            IconKey = "chip"
                        }
                    };

                case 18: // 4-3: Pure Gravity Collision Minigame
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 纯引力碰撞！",
                            Text = "离子浓雾把主波发射器糊住了！不过别慌——现在你每点一下都会直接丢出强力【引力聚怪砸击】，把整堆星体吸成一团再轰然炸飞！",
                            IconKey = "beacon"
                        }
                    };

                case 19: // 4-4: Micro Gravity Wells & Entropy Parasite
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 熵增寄生体",
                            Text = "当心角落那两颗绿紫色的【熵增寄生体】！拖得越久它们越会偷偷吸干你的倍率，趁三黑洞连锁的功夫赶紧先把它们端掉！",
                            IconKey = "nullifier"
                        }
                    };

                case 20: // 4-5: Boss Twins Alpha & Beta
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 双子机娘拦截",
                            Text = "红蓝双胞胎【阿尔法 & 贝塔】杀出来啦！她们有 3 层双核护盾，趁现在暗金主波范围大，多借外围黑洞和棱镜叠出高倍率一举击穿！",
                            IconKey = "boss"
                        }
                    };

                case 21: // 5-1: Centripetal Gravity Slope
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 向心引力坡",
                            Text = "我们进到奇点视界里了！全图的星体都在往正中央缓缓滑落——稍微沉住气等外圈缩紧一点，一发暗金波就能收割半张图！",
                            IconKey = "singularity"
                        }
                    };

                case 22: // 5-2: All-Shield Gauntlet
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 全护盾试炼",
                            Text = "老规矩，左边全是金橙色谐振环和棱镜燃料，右边堆满了护盾核、充能罐和阈值盾——先清左边叠爆倍率，再去右边横推！",
                            IconKey = "vault"
                        }
                    };

                case 23: // 5-3: All-Star Artifacts Minigame
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 三神器全开！",
                            Text = "哈哈哈！趁主脑不注意，我把【原初奇点】【超立方共振阵】【双星日冕轮】三件终极神器全焊进你主机里了！随便拍，炸翻天！",
                            IconKey = "chip"
                        }
                    };

                case 24: // 5-4: Heat Death Outpost
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 最后一道防线",
                            Text = "前面就是总主脑克罗诺斯的核心大厅！清掉这批向心聚拢的热寂前哨，咱俩今天就把 07 号观测站彻底掀翻！",
                            IconKey = "aegis"
                        }
                    };

                case 25: // 5-5: Final Boss Chronos
                    return new[]
                    {
                        new NpcGuideStep
                        {
                            Badge = "老船长巴尼 · 终局决战！",
                            Text = "总主脑【克罗诺斯】亲自上阵了！三层超厚护盾压阵——但别怕，前面收容的四位姑娘都在通讯频道里盯着呢，关键时刻她们绝不会袖手旁观！",
                            IconKey = "boss"
                        }
                    };

                default:
                    return null;
            }
        }
        public static readonly string[] SectorNames =
        {
            "第一星域 · 柯伊伯外围",
            "第二星域 · 暗物质日蚀",
            "第三星域 · 引力潮汐",
            "第四星域 · 电磁迷雾",
            "第五星域 · 奇点视界"
        };

        public static readonly string[] OpeningTerminalLines =
        {
            "> 警报：柯伊伯带 07 号观测站发生真空相变泄漏。",
            "> 外部五道防御阵列已锁死，主脑协议失控。",
            "> 调频员，使用相位脉冲打通前往奇点的航道。"
        };

        public static readonly string[] Chapter3TwistLines =
        {
            "> 警告：检测到操作员脑电波与【零号暴走奇点】频率 100.00% 吻合。",
            "> 身份更正：你不是人类，你就是被囚禁在观测舱里的奇点本体。"
        };

        public static BossDossier GetBossDossier(CampaignBossId id)
        {
            switch (id)
            {
                case CampaignBossId.Carina:
                    return new BossDossier
                    {
                        Id = CampaignBossId.Carina,
                        Name = "卡琳 (Carina)",
                        Role = "轨道防卫官",
                        ResourcePrefix = "Art/boss_carina_",
                        AccentColor = new Color(1.00f, 0.34f, 0.44f, 1f),
                        IntroBark = "“隔离舱的菜鸟？想过我这关，省着点用你的脉冲电容。”",
                        AlertBark = "“啧……外层偏转盾裂了？看来不只是运气。”",
                        LockBark = "“算力见底了？去把角落那两颗吸波浮标拆了再来吧。”",
                        BrokenBark = "“切……那种反射角度根本不讲道理吧！”",
                        WagerPrompt = "“敢不敢赌一把？禁用你的右键引力信标打赢我，我把高阶军备库钥匙给你。”",
                        PostPrompt = "“算你准头还行。强行黑进外围防线想干嘛？”",
                        ChoiceAText = "校准频率，顺便带你离开这片死寂星域。",
                        ChoiceASuccess = "“……真肉麻。行吧，以后你的激光归我调校。”",
                        ChoiceARecruitReward = "卡琳入驻观测台 · 解锁激光流与方波矩阵权限",
                        ChoiceBText = "挡路的东西顺手炸掉而已。",
                        BadEndTitle = "BAD END 01：炮口零距离过载",
                        BadEndDesc = "卡琳冷笑着把轨道主炮直接贴在了你的玻璃观察窗上——（别怕，零惩罚，重新调频！）"
                    };

                case CampaignBossId.Mira:
                    return new BossDossier
                    {
                        Id = CampaignBossId.Mira,
                        Name = "米拉 (Mira)",
                        Role = "镜面实验室首席",
                        ResourcePrefix = "Art/boss_mira_",
                        AccentColor = new Color(0.28f, 0.94f, 1.00f, 1f),
                        IntroBark = "“同屏波纹别超过 12 道，实验室会超压……听懂了吗？”",
                        AlertBark = "“嗯……干涉相位比模型预测快了 0.3 秒。”",
                        LockBark = "“太吵了，超出安全阈值。去把贴墙的泄压浮标拧开。”",
                        BrokenBark = "“唔……数据全乱了……你这家伙到底是怎么算的……”",
                        WagerPrompt = "“能控制好实验室波动吗？不用信标也能过关的话，我可以借你超频仪。”",
                        PostPrompt = "“呼……终于安静了。你是怎么算出泄压阀位置的？”",
                        ChoiceAText = "看你的公式推出来的。",
                        ChoiceASuccess = "“居然看得懂我的笔记？勉强允许你用我的超频仪吧。”",
                        ChoiceARecruitReward = "米拉入驻观测台 · 解锁超频仪与双点弦波权限",
                        ChoiceBText = "瞎点的，全靠运气。",
                        BadEndTitle = "BAD END 02：实验室退相干蒸发",
                        BadEndDesc = "米拉面无表情地按下了真空退相干按钮，顺便在实验日志上写下“噪声过大，已清除”。"
                    };

                case CampaignBossId.Vivian:
                    return new BossDossier
                    {
                        Id = CampaignBossId.Vivian,
                        Name = "薇薇安 (Vivian)",
                        Role = "视界观测官",
                        ResourcePrefix = "Art/boss_vivian_",
                        AccentColor = new Color(0.88f, 0.36f, 1.00f, 1f),
                        IntroBark = "“在没有重力的真空里，你拿什么拽断我的空间锚点？”",
                        AlertBark = "“哎呀，引力潮汐竟然被你借力打力了呢。”",
                        LockBark = "“在亚空间里挣扎吧，你的普通波纹可碰不到我。”",
                        BrokenBark = "“居然强行扯断了事件视界……呵呵，真让人心动呢。”",
                        WagerPrompt = "“不用引力信标也能打破我的黑洞视界吗？赢了就让你看看真正的奇点秘密。”",
                        PostPrompt = "“居然强行扯断了……有意思，你究竟是谁？”",
                        ChoiceAText = "07 号观测舱的调频员。",
                        ChoiceASuccess = "“呵，撒谎的男人也很迷人呢。陪你玩玩吧。”",
                        ChoiceARecruitReward = "薇薇安入驻观测台 · 解锁轨道回旋镖权限",
                        ChoiceBText = "来拆了你这破黑洞的人。",
                        BadEndTitle = "BAD END 03：被捏成奇点面条",
                        BadEndDesc = "薇薇安指尖轻轻一合，你的整个观测舱在潮汐力下被拉成了完美的量子意大利面。"
                    };

                case CampaignBossId.Twins:
                    return new BossDossier
                    {
                        Id = CampaignBossId.Twins,
                        Name = "阿尔法 & 贝塔",
                        Role = "双子星同步机娘",
                        ResourcePrefix = "Art/boss_twins_",
                        AccentColor = new Color(1.00f, 0.62f, 0.24f, 1f),
                        IntroBark = "“姐姐，奇点本体跑出来了！” “别怕，0.4 秒内同步锁死他！”",
                        AlertBark = "“呜哇！同步率下降 40%！” “稳住频段，切换双核过载！”",
                        LockBark = "“频率锁死成功！嘻嘻，奇点先生动弹不得了吧！”",
                        BrokenBark = "“呜……频率被调顺了……带我们一起去见克罗诺斯吧！”",
                        WagerPrompt = "“双子同步测试开启！禁用信标通关可得双倍军备补给！”",
                        PostPrompt = "“呼……我们好像被你的暗金频率同化了……能带我们一起走吗？”",
                        ChoiceAText = "跟紧我的频率，一起去见克罗诺斯。",
                        ChoiceASuccess = "“收到！双子星共振协议，全功率待命！”",
                        ChoiceARecruitReward = "双子星入驻观测台 · 全星域同步增幅激活",
                        ChoiceBText = "太吵了，留在电磁迷雾里吧。",
                        BadEndTitle = "BAD END 04：双子星傲娇电击",
                        BadEndDesc = "红蓝两道高频电弧同时劈在你的操作台键盘上——（重新调频，别惹双胞胎生气！）"
                    };

                default: // Chronos
                    return new BossDossier
                    {
                        Id = CampaignBossId.Chronos,
                        Name = "克罗诺斯 (Chronos)",
                        Role = "观测站总主脑",
                        ResourcePrefix = "Art/boss_chronos_",
                        AccentColor = new Color(1.00f, 0.84f, 0.30f, 1f),
                        IntroBark = "“为了保护太阳系，我必须在这里格式化你，零号奇点。”",
                        AlertBark = "“不可能……你的共振频率正在重写观测站底层协议。”",
                        LockBark = "“全系统静默锁死启动。告别了，零号。”",
                        BrokenBark = "“……输给你了。来吧，用大坍缩把这场风暴重新折叠进你的核心里。”",
                        WagerPrompt = "“终局裁决协议已启动。准备迎接太阳系防线的最高算力了吗？”",
                        PostPrompt = "“……你赢了，零号奇点。整个 07 号观测站的最高权限，交给你了。”",
                        ChoiceAText = "把风暴折叠进核心，开启无尽星海推演。",
                        ChoiceASuccess = "“……真是个不讲道理的奇点。那么，欢迎就任站长。”",
                        ChoiceARecruitReward = "全员 5 位少女集结完毕 · 永久解锁无尽推演模式",
                        ChoiceBText = "先格式化你的傲慢模块再说。",
                        BadEndTitle = "BAD END 05：总主脑强制休眠",
                        BadEndDesc = "克罗诺斯红着脸拔掉了你的总电源——（再选一次，准备迎接大结局！）"
                    };
            }
        }

        public static readonly CampaignLevelDef[] Levels =
        {
            // === 第一星域：柯伊伯外围 (1-1 ~ 1-5 精确手调参数) ===
            new CampaignLevelDef { LevelIndex=1, Sector=1, Stage=1, Code="1-1", Title="波纹校准", Subtitle="清空全部 14 颗校准节点（借棱镜连锁）", Modifier=CampaignEnvModifier.None, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=5, RewardUnlockNote="基础芯片池就绪" },
            new CampaignLevelDef { LevelIndex=2, Sector=1, Stage=2, Code="1-2", Title="奇点牵引", Subtitle="右键信标聚怪 · 双波夹击清空黑洞与微粒", Modifier=CampaignEnvModifier.None, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=6, RewardUnlockNote="掌握引力信标协同" },
            new CampaignLevelDef { LevelIndex=3, Sector=1, Stage=3, Code="1-3", Title="★ 量子保龄球", Subtitle="仅 1 发脉冲！瞄准最左尖端引爆全屏多米诺", Modifier=CampaignEnvModifier.MinigameOneShotBowling, InitialPulses=1, EnableRecharge=false, AllowRightClickBeacon=false, IsMinigame=true, RewardCoins=8, RewardUnlockNote="小游戏奖励 +8$" },
            new CampaignLevelDef { LevelIndex=4, Sector=1, Stage=4, Code="1-4", Title="碎片偏转带", Subtitle="每次点击公转 15° · 清空全部轨道节点", Modifier=CampaignEnvModifier.DebrisBelt, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=7, RewardUnlockNote="预判轨道走位" },
            new CampaignLevelDef { LevelIndex=5, Sector=1, Stage=5, Code="1-5", Title="Boss · 轨道防卫官卡琳", Subtitle="6 发频率解析装甲 + 吸波浮标拆解", Modifier=CampaignEnvModifier.None, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, IsBossLevel=true, BossId=CampaignBossId.Carina, BossArchetype=BossArchetype.DeflectorCore, BossLayers=2, BossLayerHP=1800, RewardCoins=12, RewardUnlockNote="收容卡琳 · 解锁方波矩阵" },

            // === 第二星域：暗物质日蚀 (2-1 ~ 2-5) ===
            new CampaignLevelDef { LevelIndex=6, Sector=2, Stage=1, Code="2-1", Title="日蚀盲区", Subtitle="暗物质遮蔽 + 吸波中和雷", Modifier=CampaignEnvModifier.EclipseDark, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=6 },
            new CampaignLevelDef { LevelIndex=7, Sector=2, Stage=2, Code="2-2", Title="相位灯塔", Subtitle="棱镜阵列照亮暗区", Modifier=CampaignEnvModifier.EclipseDark, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=7 },
            new CampaignLevelDef { LevelIndex=8, Sector=2, Stage=3, Code="2-3", Title="★ 薛定谔盲盒阵", Subtitle="全屏金红双态黑匣 · 卡点暴击", Modifier=CampaignEnvModifier.MinigameSchrodinger, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, IsMinigame=true, RewardCoins=9 },
            new CampaignLevelDef { LevelIndex=9, Sector=2, Stage=4, Code="2-4", Title="双频共振锁", Subtitle="相位护盾核 + 充能金库试炼", Modifier=CampaignEnvModifier.None, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=8 },
            new CampaignLevelDef { LevelIndex=10, Sector=2, Stage=5, Code="2-5", Title="Boss · 镜面首席米拉", Subtitle="绝缘奇点 + 实验室超压锁死", Modifier=CampaignEnvModifier.None, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, IsBossLevel=true, BossId=CampaignBossId.Mira, BossArchetype=BossArchetype.InsulatedSingularity, BossLayers=2, BossLayerHP=12000, RewardCoins=14, RewardUnlockNote="收容米拉 · 解锁双点弦波" },

            // === 第三星域：引力潮汐 (3-1 ~ 3-5) ===
            new CampaignLevelDef { LevelIndex=11, Sector=3, Stage=1, Code="3-1", Title="引力洋流带", Subtitle="强轨道公转与潮汐聚群", Modifier=CampaignEnvModifier.GravityCurrent, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=7 },
            new CampaignLevelDef { LevelIndex=12, Sector=3, Stage=2, Code="3-2", Title="空间孤岛断层", Subtitle="跨孤岛信标拉拢与折射破局", Modifier=CampaignEnvModifier.GravityCurrent, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=8 },
            new CampaignLevelDef { LevelIndex=13, Sector=3, Stage=3, Code="3-3", Title="★ 芯片传送带", Subtitle="系统赐予强力高阶芯片体验狂轰", Modifier=CampaignEnvModifier.MinigameConveyor, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, IsMinigame=true, RewardCoins=10 },
            new CampaignLevelDef { LevelIndex=14, Sector=3, Stage=4, Code="3-4", Title="偏振相位环", Subtitle="阻尼阈值盾与黑洞集群", Modifier=CampaignEnvModifier.DebrisBelt, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=9 },
            new CampaignLevelDef { LevelIndex=15, Sector=3, Stage=5, Code="3-5", Title="Boss · 视界观测官薇薇安", Subtitle="双子引力潮汐 + 第三章身份反转", Modifier=CampaignEnvModifier.GravityCurrent, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, IsBossLevel=true, BossId=CampaignBossId.Vivian, BossArchetype=BossArchetype.TwinSupernova, BossLayers=3, BossLayerHP=60000, RewardCoins=16, RewardUnlockNote="觉醒零号奇点 · 解锁回旋镖" },

            // === 第四星域：电磁迷雾 (4-1 ~ 4-5) ===
            new CampaignLevelDef { LevelIndex=16, Sector=4, Stage=1, Code="4-1", Title="暗金觉醒", Subtitle="零号奇点暗金主波首次出击", Modifier=CampaignEnvModifier.IonFog, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=8 },
            new CampaignLevelDef { LevelIndex=17, Sector=4, Stage=2, Code="4-2", Title="太空反光镜壁", Subtitle="四壁高频反射干涉狂潮", Modifier=CampaignEnvModifier.IonFog, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=9 },
            new CampaignLevelDef { LevelIndex=18, Sector=4, Stage=3, Code="4-3", Title="★ 纯引力碰撞", Subtitle="禁用常规波 · 纯引力信标牵引对撞", Modifier=CampaignEnvModifier.MinigameBeaconOnly, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, IsMinigame=true, RewardCoins=11 },
            new CampaignLevelDef { LevelIndex=19, Sector=4, Stage=4, Code="4-4", Title="微型重力井", Subtitle="多黑洞联锁与熵增寄生体", Modifier=CampaignEnvModifier.GravityCurrent, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=10 },
            new CampaignLevelDef { LevelIndex=20, Sector=4, Stage=5, Code="4-5", Title="Boss · 双子星阿尔法&贝塔", Subtitle="同步频率封锁 · 双核护盾", Modifier=CampaignEnvModifier.IonFog, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, IsBossLevel=true, BossId=CampaignBossId.Twins, BossArchetype=BossArchetype.TwinSupernova, BossLayers=3, BossLayerHP=240000, RewardCoins=18, RewardUnlockNote="收容双子星" },

            // === 第五星域：奇点视界 (5-1 ~ 5-5) ===
            new CampaignLevelDef { LevelIndex=21, Sector=5, Stage=1, Code="5-1", Title="向心引力坡", Subtitle="全图星体向中心奇点汇聚", Modifier=CampaignEnvModifier.SingularityPull, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=9 },
            new CampaignLevelDef { LevelIndex=22, Sector=5, Stage=2, Code="5-2", Title="全护盾混合潮", Subtitle="护盾核、充能罐与阈值盾齐发", Modifier=CampaignEnvModifier.SingularityPull, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=10 },
            new CampaignLevelDef { LevelIndex=23, Sector=5, Stage=3, Code="5-3", Title="★ 全明星神器带", Subtitle="系统装载三神器体验终极交响", Modifier=CampaignEnvModifier.MinigameAllStar, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, IsMinigame=true, RewardCoins=12 },
            new CampaignLevelDef { LevelIndex=24, Sector=5, Stage=4, Code="5-4", Title="真空热寂缩圈", Subtitle="高压熵增前哨决战", Modifier=CampaignEnvModifier.SingularityPull, InitialPulses=4, EnableRecharge=true, AllowRightClickBeacon=true, RewardCoins=12 },
            new CampaignLevelDef { LevelIndex=25, Sector=5, Stage=5, Code="5-5", Title="终章 Boss · 主脑克罗诺斯", Subtitle="全员 4 位少女破壁支援 · 终局大坍缩", Modifier=CampaignEnvModifier.SingularityPull, InitialPulses=5, EnableRecharge=true, AllowRightClickBeacon=true, IsBossLevel=true, BossId=CampaignBossId.Chronos, BossArchetype=BossArchetype.TwinSupernova, BossLayers=3, BossLayerHP=950000, RewardCoins=25, RewardUnlockNote="通关全战役 · 解锁无尽推演" }
        };

        public static CampaignLevelDef GetLevel(int levelIndex)
        {
            int idx = Mathf.Clamp(levelIndex - 1, 0, Levels.Length - 1);
            return Levels[idx];
        }
    }
}
