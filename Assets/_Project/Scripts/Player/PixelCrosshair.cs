using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonOfDoom
{
    /// <summary>
    /// Positions a crisp pixel crosshair at the mouse world position.
    /// </summary>
    public class PixelCrosshair : MonoBehaviour
    {
        [SerializeField] private bool hideSystemCursor = false;

        private Camera _mainCamera;

        private void OnEnable()
        {
            if (hideSystemCursor)
            {
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            if (hideSystemCursor)
            {
                Cursor.visible = true;
            }
        }

        private void LateUpdate()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null)
                {
                    return;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            float depth = Mathf.Abs(_mainCamera.transform.position.z - transform.position.z);
            Vector3 worldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
            worldPos.z = 0f;
            transform.position = worldPos;
        }
    }
}
