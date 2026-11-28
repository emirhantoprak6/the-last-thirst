using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX || UNITY_WSA
using UnityEngine.InputSystem.Switch;
#endif

namespace Velum.Input
{
    public enum GirdiCihazi
    {
        Yok,
        KlavyeFare,
        Gamepad
    }

    public enum KolAilesi
    {
        Yok,
        Xbox,
        PlayStation,
        Switch,
        Genel
    }

    public static class VelumInput
    {
        public static event Action CihazDegisti;

        public static event Action<Gamepad> KolBaglandi;

        public static event Action<Gamepad> KolKoptu;

        public static GirdiCihazi SonCihaz { get; private set; } = GirdiCihazi.Yok;
        public static KolAilesi Aile { get; private set; } = KolAilesi.Yok;

        public static Gamepad AktifKol { get; private set; }

        public static bool GamepadAktif => SonCihaz == GirdiCihazi.Gamepad;
        public static bool KolVar => Gamepad.all.Count > 0;

        public static string AileAdi
        {
            get
            {
                switch (Aile)
                {
                    case KolAilesi.Xbox: return "XBOX";
                    case KolAilesi.PlayStation: return "PLAYSTATION";
                    case KolAilesi.Switch: return "SWITCH";
                    case KolAilesi.Genel: return "KOL";
                    default: return "KLAVYE";
                }
            }
        }

        public static string SecGlyph => Aile == KolAilesi.PlayStation ? "✕"
            : Aile == KolAilesi.Switch ? "B" : "A";

        public static string GeriGlyph => Aile == KolAilesi.PlayStation ? "○"
            : Aile == KolAilesi.Switch ? "A" : "B";

        public static string EtkilesimGlyph => Aile == KolAilesi.PlayStation ? "□"
            : Aile == KolAilesi.Switch ? "Y" : "X";

        public static string NisanGlyph => Aile == KolAilesi.PlayStation ? "L2"
            : Aile == KolAilesi.Switch ? "ZL" : "LT";

        public static string AtesGlyph => Aile == KolAilesi.PlayStation ? "R2"
            : Aile == KolAilesi.Switch ? "ZR" : "RT";

        public static string KosGlyph => Aile == KolAilesi.PlayStation ? "L3"
            : Aile == KolAilesi.Switch ? "L3" : "LS";

        public static string DuraklatGlyph => "START";

        public static int EtkilesimGlyphMode
        {
            get
            {
                if (!GamepadAktif) return 0;
                switch (Aile)
                {
                    case KolAilesi.Xbox: return 1;
                    case KolAilesi.PlayStation: return 2;
                    case KolAilesi.Switch: return 3;
                    case KolAilesi.Genel: return 4;
                    default: return 4;
                }
            }
        }

        private static bool _kurulu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StatikleriSifirla()
        {
            _kurulu = false;
            SonCihaz = GirdiCihazi.Yok;
            Aile = KolAilesi.Yok;
            AktifKol = null;
            CihazDegisti = null;
            KolBaglandi = null;
            KolKoptu = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Kur()
        {
            if (_kurulu) return;
            _kurulu = true;

            InputSystem.onEvent += OlayGeldi;
            InputSystem.onDeviceChange += AygitDegisti;

            SonCihaz = GirdiCihazi.KlavyeFare;

            if (Gamepad.all.Count > 0)
            {
                AktifKol = Gamepad.all[0];
                Aile = AileBul(AktifKol);
            }
        }

        private static void OlayGeldi(InputEventPtr eventPtr, InputDevice device)
        {
            if (!eventPtr.valid || device == null) return;

            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>()) return;
            if (!(device is Gamepad) && !(device is Keyboard) && !(device is Mouse)) return;
            if (!GercekDokunus(eventPtr, device)) return;

            if (device is Gamepad kol)
            {
                CihazAyarla(GirdiCihazi.Gamepad, kol);
            }
            else
            {
                CihazAyarla(GirdiCihazi.KlavyeFare, null);
            }
        }

        private static bool GercekDokunus(InputEventPtr eventPtr, InputDevice device)
        {
            float esik = device is Gamepad ? 0.35f : 0.5f;
            foreach (InputControl c in eventPtr.EnumerateChangedControls(device, esik))
                if (c != null) return true;
            return false;
        }

        private static void AygitDegisti(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad kol)) return;

            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                case InputDeviceChange.Enabled:

                    KolAilesi yeni = AileBul(kol);
                    bool aileDegisti = yeni != Aile;
                    Aile = yeni;
                    if (aileDegisti || GamepadAktif) CihazDegisti?.Invoke();
                    KolBaglandi?.Invoke(kol);
                    break;

                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                case InputDeviceChange.Disabled:
                    if (AktifKol == kol) AktifKol = null;
                    if (Gamepad.all.Count == 0) Aile = KolAilesi.Yok;
                    KolKoptu?.Invoke(kol);
                    CihazDegisti?.Invoke();
                    break;
            }
        }

        private static void CihazAyarla(GirdiCihazi cihaz, Gamepad kol)
        {
            bool degisti = SonCihaz != cihaz;
            SonCihaz = cihaz;

            if (kol != null)
            {
                AktifKol = kol;
                KolAilesi yeni = AileBul(kol);
                if (yeni != Aile)
                {
                    Aile = yeni;
                    degisti = true;
                }
            }

            if (degisti) CihazDegisti?.Invoke();
        }

        private static KolAilesi AileBul(Gamepad kol)
        {
            if (kol == null) return KolAilesi.Yok;

            if (kol is XInputController) return KolAilesi.Xbox;
            if (kol is DualShockGamepad) return KolAilesi.PlayStation;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX || UNITY_WSA
            if (kol is SwitchProControllerHID) return KolAilesi.Switch;
#endif

            InputDeviceDescription d = kol.description;
            string s = ((d.manufacturer ?? "") + " " + (d.product ?? "") + " " + (d.interfaceName ?? "")).ToLowerInvariant();

            if (s.Contains("xbox") || s.Contains("xinput") || s.Contains("microsoft")) return KolAilesi.Xbox;
            if (s.Contains("playstation") || s.Contains("dualshock") || s.Contains("dualsense") ||
                s.Contains("sony") || s.Contains("wireless controller")) return KolAilesi.PlayStation;
            if (s.Contains("switch") || s.Contains("nintendo") || s.Contains("pro controller")) return KolAilesi.Switch;

            return KolAilesi.Genel;
        }
    }
}
