using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LinceMultipleLovers
{
    public static class ModConfig
    {
        private static ConfigFile _config = null!;

        // 配置项
        public static ConfigEntry<bool> EnableMultipleLovers { get; private set; } = null!;
        public static ConfigEntry<bool> BypassSingleCheck { get; private set; } = null!;
        public static ConfigEntry<bool> AlwaysSingleCheck { get; private set; } = null!;
        public static ConfigEntry<bool> AllowLoveActivity { get; private set; } = null!;
        public static ConfigEntry<bool> ForceNoLoveHistory { get; private set; } = null!;
        public static ConfigEntry<bool> LockLoverId { get; private set; } = null!;
        public static ConfigEntry<bool> DebugMode { get; private set; } = null!;
        public static ConfigEntry<KeyboardShortcut> ConfigUiHotkey { get; private set; } = null!;
        public static ConfigEntry<int> ActiveLoverId { get; private set; } = null!;
        public static ConfigEntry<bool> AboutShown { get; private set; } = null!;
        public static ConfigEntry<string> FeedbackInfo { get; private set; } = null!;

        public static void Init(ConfigFile config)
        {
            _config = config;

            EnableMultipleLovers = config.Bind(
                "通用设置",
                "启用多恋人功能",
                true,
                "启用多恋人功能，允许同时拥有多个恋人"
            );

            BypassSingleCheck = config.Bind(
                "通用设置",
                "绕过单身检查",
                true,
                "已有恋人时仍允许继续告白，并按当前剧情角色自动隔离单身判定（自动放行未恋爱角色的被表白事件、定情选项与暧昧分支）"
            );

            AlwaysSingleCheck = config.Bind(
                "通用设置",
                "主角始终判定为单身",
                false,
                "全局强制单身判定（含毕业单身结局/单身主义，日常多恋人游玩无需开启）"
            );

            AllowLoveActivity = config.Bind(
                "通用设置",
                "允许恋爱活动",
                true,
                "仅在开启「主角始终判定为单身」时生效：强制单身期间豁免 5 项恋爱约会行动解锁"
            );

            ForceNoLoveHistory = config.Bind(
                "通用设置",
                "强制无恋爱经历",
                false,
                "开启时条件 [11,3] 始终判定为未发生（用于毕业刷出母胎单身相亲对象冯馨月/涂嘉城），日常游玩保持关闭"
            );

            LockLoverId = config.Bind(
                "通用设置",
                "锁定loverId",
                false,
                "开启后固定当前活跃恋人（约会行动与毕业陪伴对象），不被地图交互自动切走"
            );

            DebugMode = config.Bind(
                "调试设置",
                "启用调试日志",
                true,
                "启用调试日志输出"
            );

            ConfigUiHotkey = config.Bind(
                "快捷键",
                "配置界面快捷键",
                new KeyboardShortcut(KeyCode.F7),
                "打开或关闭游戏内多恋人配置界面，可在配置文件或游戏内界面修改"
            );
            if (ConfigUiHotkey.Value.MainKey == KeyCode.Escape)
            {
                ConfigUiHotkey.Value = new KeyboardShortcut(KeyCode.F7);
                config.Save();
                LinceMultipleLoversPlugin.Log.LogWarning("配置快捷键不能使用 Escape，已恢复为 F7");
            }

            ActiveLoverId = config.Bind(
                "快捷键",
                "活跃恋人ID",
                0,
                "当前恋爱活动互动的恋人角色ID"
            );

            AboutShown = config.Bind("关于", "已显示关于群芳", false, "首次加载插件时自动显示关于群芳页面");

            // 反馈说明（只读）
            FeedbackInfo = config.Bind(
                "关于",
                "反馈说明",
                "如遇Bug请联系: lincexu@qq.com",
                "【重要】如遇Bug请联系: lincexu@qq.com"
            );

            // 监听配置变更事件
            EnableMultipleLovers.SettingChanged += OnSettingChanged;
            BypassSingleCheck.SettingChanged += OnSettingChanged;
            AlwaysSingleCheck.SettingChanged += OnSettingChanged;
            AllowLoveActivity.SettingChanged += OnSettingChanged;
            ForceNoLoveHistory.SettingChanged += OnSettingChanged;
            LockLoverId.SettingChanged += OnSettingChanged;
            DebugMode.SettingChanged += OnSettingChanged;
            ConfigUiHotkey.SettingChanged += OnSettingChanged;
            ActiveLoverId.SettingChanged += OnSettingChanged;
            AboutShown.SettingChanged += OnSettingChanged;

            LinceMultipleLoversPlugin.Log.LogInfo("配置初始化完成");
        }

        public static void Shutdown()
        {
            if (EnableMultipleLovers != null) EnableMultipleLovers.SettingChanged -= OnSettingChanged;
            if (BypassSingleCheck != null) BypassSingleCheck.SettingChanged -= OnSettingChanged;
            if (AlwaysSingleCheck != null) AlwaysSingleCheck.SettingChanged -= OnSettingChanged;
            if (AllowLoveActivity != null) AllowLoveActivity.SettingChanged -= OnSettingChanged;
            if (ForceNoLoveHistory != null) ForceNoLoveHistory.SettingChanged -= OnSettingChanged;
            if (LockLoverId != null) LockLoverId.SettingChanged -= OnSettingChanged;
            if (DebugMode != null) DebugMode.SettingChanged -= OnSettingChanged;
            if (ConfigUiHotkey != null) ConfigUiHotkey.SettingChanged -= OnSettingChanged;
            if (ActiveLoverId != null) ActiveLoverId.SettingChanged -= OnSettingChanged;
            if (AboutShown != null) AboutShown.SettingChanged -= OnSettingChanged;
        }

        public static void Save()
        {
            _config?.Save();
        }

        /// <summary>
        /// 配置变更事件处理
        /// </summary>
        private static void OnSettingChanged(object sender, EventArgs e)
        {
            LinceMultipleLoversPlugin.Log.LogInfo("配置项已变更");
        }
    }
}
