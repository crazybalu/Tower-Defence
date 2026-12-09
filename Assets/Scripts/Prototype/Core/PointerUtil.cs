using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype
{
    /// <summary>
    /// 指针工具：项目仅启用 Input System，旧 Input API 与 OnMouseDown 均不可用。
    /// 统一读取鼠标左键 / 触屏主触点（H5 手机端），供底部输入分发器轮询。
    /// </summary>
    public static class PointerUtil
    {
        /// <summary>本帧是否按下（鼠标左键或触屏主触点）</summary>
        public static bool PressedThisFrame(out Vector2 screenPos)
        {
            var touch = Touchscreen.current;
            var mouse = Mouse.current;
            bool touchPressed = touch != null && touch.primaryTouch.press.wasPressedThisFrame;
            bool mousePressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
            screenPos = touchPressed ? touch.primaryTouch.position.ReadValue()
                    : mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return touchPressed || mousePressed;
        }

        /// <summary>当前指针屏幕坐标（优先触屏主触点）</summary>
        public static Vector2 Position
        {
            get
            {
                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.isPressed) return touch.primaryTouch.position.ReadValue();
                var mouse = Mouse.current;
                return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            }
        }

        /// <summary>屏幕坐标 → 世界坐标（取主相机）</summary>
        public static Vector3 ScreenToWorld(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            return cam != null ? cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f)) : Vector3.zero;
        }
    }
}
