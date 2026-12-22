using UnityEngine.InputSystem;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// 当 Mod 的配置面板或关于面板打开（及关闭按键释放过渡帧）时，
    /// 屏蔽游戏本体 Control 的所有快捷键与按键查询，防止 Esc / Tab / 1 / 2 / Space 等穿透触发游戏界面。
    /// </summary>
    public static class ModalInputBlockerPatch
    {
        public static bool Control_IsPhase_Prefix(ref bool __result)
        {
            if (ReferenceConfigPanelController.IsGameInputBlocked)
            {
                __result = false;
                return false;
            }
            return true;
        }

        public static bool Control_GetKey_Prefix(ref bool __result)
        {
            if (ReferenceConfigPanelController.IsGameInputBlocked)
            {
                __result = false;
                return false;
            }
            return true;
        }

        public static bool Control_Update_Prefix()
        {
            return !ReferenceConfigPanelController.IsGameInputBlocked;
        }
    }
}
