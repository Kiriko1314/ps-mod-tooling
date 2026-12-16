// 自动生成：勿手改。数据源=已退役重建件的定制 CSV 与 zhb5 酒池定稿。
using System.Collections.Generic;

namespace ZhbTweaks;

internal static class TweakData
{
    // 酒池：删除 19 款（杂酒+常见档）后 38 款重配权重，总和=1,000,000
    public static readonly string[] WineRemoveIds = {
        "be_misc_wine",
        "be_banzhan_suanku_wine",
        "be_bipo_liuguang_wine",
        "be_chili_wine",
        "be_chimadu_wine",
        "be_cucumber_wine",
        "be_daopo_shuanggan_wine",
        "be_gusui_wine",
        "be_lemon_wine",
        "be_maigan_niang_wine",
        "be_mijin_wanzhao_wine",
        "be_rice_wine",
        "be_sichuan_pepper_wine",
        "be_suantian_banzhan_wine",
        "be_sugarcane_wine",
        "be_wheat_wine",
        "be_wormwood_wine",
        "be_yellow_grape_wine",
        "be_yidiao_wine",
    };
    public static readonly Dictionary<string, int> WineWeights = new Dictionary<string, int> {
        ["be_bimai_liujin_wine"] = 40440,
        ["be_cuiyu_qingzhu_wine"] = 40440,
        ["be_huazhe_liunian_wine"] = 40440,
        ["be_jiangyuan_xiangfeng_wine"] = 40440,
        ["be_jieban_yuxi_wine"] = 40441,
        ["be_lychee_chili_wine"] = 40441,
        ["be_lychee_rice_wine"] = 40441,
        ["be_lychee_wormwood_wine"] = 40441,
        ["be_mobai_qinglu_wine"] = 40441,
        ["be_moning_qingxiao_wine"] = 40443,
        ["be_moxiang_miniang_wine"] = 40443,
        ["be_qingti_weifeng_wine"] = 40443,
        ["be_qingxi_liuchun_wine"] = 40443,
        ["be_wujian_liubai_wine"] = 40443,
        ["be_zilu_jinfeng_wine"] = 40443,
        ["be_cuofu_wine"] = 34060,
        ["be_green_grape_wine"] = 34060,
        ["be_jasmine_wine"] = 34060,
        ["be_lychee_wine"] = 34060,
        ["be_moli_qingti_wine"] = 34060,
        ["be_nian_heshi_wine"] = 30379,
        ["be_guixin_chisu_wine"] = 22112,
        ["be_jianghen_chenzhe_wine"] = 22112,
        ["be_zhuolei_xiandan_wine"] = 22112,
        ["be_bayberry_wine"] = 14825,
        ["be_osmanthus_wine"] = 14825,
        ["be_yujin_wine"] = 11716,
        ["be_chenyuan_miniang_wine"] = 10822,
        ["be_konggu_kuai_wine"] = 10822,
        ["be_lengxing_ruzhan_wine"] = 10822,
        ["be_xingluo_maitian_wine"] = 10822,
        ["be_xingzhui_qingteng_wine"] = 9364,
        ["be_yexiang_chenji_wine"] = 9364,
        ["be_midautumn_osmanthus_wine"] = 9175,
        ["be_cuoji_shu_wine"] = 5393,
        ["be_stardust_berry_wine"] = 3336,
        ["be_void_plum_wine"] = 3336,
        ["be_xingchen_wange_wine"] = 1740,
    };
    // 香水描述与酒窖告示属第三方 mod 的本地化文本载体，不随本仓库分发。
    // 逐条改动口径见 manifest/tweaks.json；数值逻辑（酒池权重、罪证额度）不受影响。
    public static readonly Dictionary<string, Dictionary<string, string>> PerfumeDesc =
        new Dictionary<string, Dictionary<string, string>>();
    public static readonly Dictionary<string, string> WineNotice =
        new Dictionary<string, string>();
}
