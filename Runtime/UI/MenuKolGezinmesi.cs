using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Velum.UI
{
    public class MenuKolGezinmesi : MonoBehaviour
    {
        [Tooltip("Yön basılı tutulunca ilk tekrar öncesi bekleme (s).")]
        [SerializeField] private float _ilkTekrar = 0.4f;
        [Tooltip("Basılı tutulan yönün tekrar aralığı (s).")]
        [SerializeField] private float _tekrarAraligi = 0.12f;
        [Tooltip("Çubuğun yön sayılacağı eşik (0–1).")]
        [Range(0.2f, 0.9f)] [SerializeField] private float _esik = 0.5f;

        private VelumMenus _menu;
        private InputAction _yon;
        private InputAction _sec;
        private InputActionAsset _klavyeFareUI;
        private MoveDirection _sonYon = MoveDirection.None;
        private float _sonrakiAdim;
        private AxisEventData _eksen;
        private BaseEventData _temel;
        private EventSystem _esOlaylari;

        private void Awake()
        {
            _menu = GetComponent<VelumMenus>();
            _yon = new InputAction("VelumMenuKolYon", InputActionType.Value, expectedControlType: "Vector2");
            _yon.AddBinding("<Gamepad>/dpad");
            _yon.AddBinding("<Gamepad>/leftStick");
            _sec = new InputAction("VelumMenuKolSec", InputActionType.Button, "<Gamepad>/buttonSouth");
        }

        private void OnEnable()
        {
            _yon.Enable();
            _sec.Enable();
        }

        private void OnDisable()
        {
            _yon.Disable();
            _sec.Disable();
        }

        private void OnDestroy()
        {
            _yon.Dispose();
            _sec.Dispose();
            if (_klavyeFareUI != null) Destroy(_klavyeFareUI);
        }

        private void Start() => ModuluKlavyeFareyeIndir();

        private void Update()
        {
            if (_menu == null || !_menu.IsOpen)
            {
                _sonYon = MoveDirection.None;
                return;
            }
            EventSystem es = EventSystem.current;
            if (es == null) return;
            if (_klavyeFareUI == null) ModuluKlavyeFareyeIndir();
            GameObject sel = es.currentSelectedGameObject;
            if (sel == null || !sel.activeInHierarchy) return;

            if (_sec.WasPressedThisFrame())
            {
                if (_temel == null || _esOlaylari != es) OlaylariHazirla(es);
                _temel.Reset();
                ExecuteEvents.Execute(sel, _temel, ExecuteEvents.submitHandler);
                return;
            }

            Vector2 v = _yon.ReadValue<Vector2>();
            MoveDirection yon = MoveDirection.None;
            if (v.sqrMagnitude >= _esik * _esik)
            {
                if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) yon = v.x > 0f ? MoveDirection.Right : MoveDirection.Left;
                else yon = v.y > 0f ? MoveDirection.Up : MoveDirection.Down;
            }
            if (yon == MoveDirection.None)
            {
                _sonYon = MoveDirection.None;
                return;
            }

            float t = Time.unscaledTime;
            if (yon != _sonYon) _sonrakiAdim = t + _ilkTekrar;
            else if (t >= _sonrakiAdim) _sonrakiAdim = t + _tekrarAraligi;
            else return;
            _sonYon = yon;

            if (_eksen == null || _esOlaylari != es) OlaylariHazirla(es);
            _eksen.Reset();
            _eksen.moveDir = yon;
            _eksen.moveVector = v;
            ExecuteEvents.Execute(sel, _eksen, ExecuteEvents.moveHandler);
        }

        private void OlaylariHazirla(EventSystem es)
        {
            _esOlaylari = es;
            _eksen = new AxisEventData(es);
            _temel = new BaseEventData(es);
        }

        private void ModuluKlavyeFareyeIndir()
        {
            EventSystem es = EventSystem.current;
            if (es == null || !es.TryGetComponent(out InputSystemUIInputModule modul)) return;

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "VelumMenu_KlavyeFare";
            InputActionMap ui = asset.AddActionMap("UI");
            InputAction nav = ui.AddAction("Navigate", InputActionType.Value, expectedControlLayout: "Vector2");
            nav.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            nav.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            InputAction submit = ui.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
            submit.AddBinding("<Keyboard>/numpadEnter");
            submit.AddBinding("<Keyboard>/space");
            ui.AddAction("Cancel", InputActionType.Button);
            ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            ui.AddAction("RightClick", InputActionType.PassThrough, "<Mouse>/rightButton", expectedControlLayout: "Button");
            ui.AddAction("MiddleClick", InputActionType.PassThrough, "<Mouse>/middleButton", expectedControlLayout: "Button");
            ui.AddAction("ScrollWheel", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            ui.AddAction("TrackedDevicePosition", InputActionType.PassThrough, expectedControlLayout: "Vector3");
            ui.AddAction("TrackedDeviceOrientation", InputActionType.PassThrough, expectedControlLayout: "Quaternion");

            modul.actionsAsset = asset;
            modul.point = InputActionReference.Create(ui.FindAction("Point"));
            modul.move = InputActionReference.Create(nav);
            modul.submit = InputActionReference.Create(submit);
            modul.cancel = InputActionReference.Create(ui.FindAction("Cancel"));
            modul.leftClick = InputActionReference.Create(ui.FindAction("Click"));
            modul.rightClick = InputActionReference.Create(ui.FindAction("RightClick"));
            modul.middleClick = InputActionReference.Create(ui.FindAction("MiddleClick"));
            modul.scrollWheel = InputActionReference.Create(ui.FindAction("ScrollWheel"));
            modul.trackedDevicePosition = InputActionReference.Create(ui.FindAction("TrackedDevicePosition"));
            modul.trackedDeviceOrientation = InputActionReference.Create(ui.FindAction("TrackedDeviceOrientation"));
            asset.Enable();
            _klavyeFareUI = asset;
        }
    }
}
