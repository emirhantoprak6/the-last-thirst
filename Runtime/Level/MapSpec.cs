using System;
using System.Collections.Generic;
using UnityEngine;

namespace Velum.Level
{
    public enum PlacementKind { Zemin, Landmark, Dekor, Backdrop }

    public enum MarkerKind { SinematikYuva, YanCep, AmbientZone }

    public enum DeathKind { Yok, Sis, Duman, Efendi }

    public enum EdgeSide { Iki, Sol, Sag }

    [Serializable]
    public class GatePose
    {
        [Tooltip("Kapı soketinin dünya konumu (zemin hizası). Komşu alanın aynı kapısıyla birebir aynı olmalı (fark ≤ 2 cm).")]
        public Vector3 position;
        [Tooltip("Rota yönü (Y açısı, derece). Kapıdan geçerken oyuncunun baktığı yön.")]
        public float yaw;

        public Quaternion Rotation => Quaternion.Euler(0f, yaw, 0f);
    }

    [Serializable]
    public class ModuleStep
    {
        [Tooltip("Modül prefab adı (Prefabs/Modules/<ad>.prefab). Prefab boşsa kurucu bu adla arar.")]
        public string moduleName;
        [Tooltip("Onaylı modül prefab'ı (MOD_*). Boşsa kurucu yerine _Debug/BekleyenModel işareti koyar.")]
        public GameObject prefab;
        [Tooltip("Bulmaca kodu (REGENERATION P-01…P-16). Boş = bulmaca yok.")]
        public string puzzleId;
        [Tooltip("Önceki çıkış soketine göre ek kayma (soketin yerel ekseninde, m). Sıfır = soket sokete oturur.")]
        public Vector3 offset;
        [Tooltip("Önceki çıkış yönüne eklenen dönüş (derece).")]
        public float yawOffset;
        [Tooltip("Olayın yatay rota boyu (m, şartname). Prefab yokken rota imleci bu kadar ilerler.")]
        public float fallbackLength = 20f;
        [Tooltip("Olay adı (şartname olay tablosu). Modül adı boşsa olay yalnız yürüyüş/manzara/sinematiktir; kurucu modül koymaz.")]
        public string label;
        [Tooltip("Olayın planlanan süresi (sn). Süre kapısı toplar (Anayasa 18).")]
        public float seconds;
        [Tooltip("Olay sonunda planlanan kot (Y, m).")]
        public float plannedY;
        [Tooltip("Olay sonunda checkpoint (R). Aralık ≤ 45 sn = rota m / 2.5 m/s (Anayasa 9).")]
        public bool checkpoint;
        [Tooltip("Bu olayda mümkün ölüm türü (Anayasa 9).")]
        public DeathKind death;
    }

    [Serializable]
    public class ClusterRule
    {
        public string label;
        [Tooltip("Küme merkezi (dünya, m). Y yaklaşık; parçalar aşağı ışınla oturur.")]
        public Vector3 center;
        [Tooltip("Yarıçap (m).")]
        public float radius = 10f;
        [Tooltip("Aile adları (prefab adı _0N'siz, örn. RubbleRock; tek varyant için CaveArch_03). Varyantlar sırayla dönülür (hepsi kullanılır, yan yana aynısı gelmez); seed konum/yaw/ölçek seçer.")]
        public List<string> families = new List<string>();
        [Tooltip("Parça sayısı (3–5 önerilir; dekor kümelerinde fazlası serbest).")]
        public int count = 4;
        public int seed;
        [Tooltip("Büyük : orta : küçük ölçek oranı (Anayasa 13).")]
        public Vector3 scaleSteps = new Vector3(1f, 0.6f, 0.35f);
        [Tooltip("En büyük parçanın ölçeği, katalog 'Ölçek' çarpanının katı (0.8–1.5; omurga ≤ 2.5).")]
        public float baseScale = 1f;
        [Tooltip("İstila (duman kabuğu) kümesi: rotanın 2 m dışında, collider'sız (SmokeCrustRock hariç).")]
        public bool invasion;
    }

    [Serializable]
    public class EdgeRule
    {
        public string label;
        public List<string> families = new List<string>();
        [Tooltip("Rota aralığı başı (0 = giriş kapısı, 1 = çıkış).")]
        [Range(0f, 1f)] public float fromT;
        [Range(0f, 1f)] public float toT = 1f;
        [Tooltip("Ortalama aralık (m).")]
        public float spacing = 6f;
        [Tooltip("Rota ekseninden en az / en çok uzaklık (m). En az ≥ 2 (koridor + istila payı).")]
        public float offsetMin = 2f;
        public float offsetMax = 5f;
        public EdgeSide side = EdgeSide.Iki;
        public int seed;
        [Tooltip("Ölçek aralığı, katalog 'Ölçek' çarpanının katı.")]
        public Vector2 scaleRange = new Vector2(0.8f, 1.2f);
        public bool invasion;
    }

    [Serializable]
    public class Placement
    {
        [Tooltip("Hiyerarşide görünen ad.")]
        public string label;
        public GameObject prefab;
        public PlacementKind kind = PlacementKind.Dekor;
        [Tooltip("Dünya konumu. Zemine oturtulacaksa Y yaklaşık verilir; ışın buradan +2 m yukarıdan atılır.")]
        public Vector3 position;
        [Tooltip("Y açısı (derece).")]
        public float yaw;
        [Tooltip("Mutlak tekdüze ölçek (katalogdaki rol çarpanı dahil).")]
        public float scale = 1f;
        [Tooltip("Aşağı ışınla zemine oturtulsun mu (Anayasa 5). Zemin ve backdrop için kapalı.")]
        public bool snapToGround = true;
        [Tooltip("Collider'ları kapatılır (Anayasa 4: oyuncunun giremeyeceği yerdeki dekor, örn. kapalı ev kabuğu içindeki sinematik set).")]
        public bool noCollider;
    }

    [Serializable]
    public class CameraPoint
    {
        public string label;
        public Vector3 position;
        [Tooltip("Kameranın baktığı dünya noktası.")]
        public Vector3 lookAt;
        [Tooltip("Görsel şölen noktası mı (Bölüm 4).")]
        public bool feast;
    }

    [Serializable]
    public class MarkerPoint
    {
        public string label;
        public MarkerKind kind;
        public Vector3 position;
        [Tooltip("Trigger/alan boyutu (m).")]
        public Vector3 size = new Vector3(20f, 4f, 20f);
    }

    [CreateAssetMenu(fileName = "A0X", menuName = "Velum/Harita/MapSpec")]
    public sealed class MapSpec : ScriptableObject
    {
        [Header("Kimlik")]
        [Tooltip("Alan kimliği: A00…A06.")]
        public string areaId = "A00";
        [Tooltip("Görünen ad (şartname).")]
        public string displayName;
        [Tooltip("Sahne adı eki: sahne = <areaId>_<ek>.unity.")]
        public string sceneSuffix;
        [Tooltip("Emirhan onayladı (alan-0X-onay). Kilitliyken kurucu sahneye dokunmaz.")]
        public bool locked;

        [Header("Rota")]
        [Tooltip("İleri rota uzunluğu (m).")]
        public float routeLength;
        [Tooltip("Giriş kotu (Y, m).")]
        public float elevationStart;
        [Tooltip("Çıkış kotu (Y, m).")]
        public float elevationEnd;
        [Tooltip("Rotanın uçurum yakınından geçmesi gereken en az oranı (Anayasa 15). A00 = 0.")]
        [Range(0f, 1f)] public float cliffRatioMin = 0.35f;
        [Tooltip("Alanın hedef oynanış süresi (sn, HARITA_YENIDEN Bölüm 4). Süre kapısı: olay toplamı ≥ %85 (Anayasa 18).")]
        public float targetSeconds;

        [Header("Kapılar")]
        public GatePose entryGate = new GatePose();
        public GatePose exitGate = new GatePose();
        [Tooltip("Çıkış kapısının ortak platformu (yalnız çıkış tarafı kurar; giriş tarafında sadece soket + checkpoint).")]
        public GameObject gatePlatformPrefab;
        [Tooltip("Kapı platformu ölçeği.")]
        public float gatePlatformScale = 6f;

        [Header("Akış (World_Master)")]
        [Tooltip("Oyuncu bu kutunun içindeyken alan 'mevcut' sayılır; komşularla örtüşebilir.")]
        public Bounds streamBounds = new Bounds(Vector3.zero, new Vector3(800f, 400f, 800f));

        [Header("İçerik")]
        [Tooltip("Girişten çıkışa soketten sokete dizilen modüller (Bölüm 5–6).")]
        public List<ModuleStep> modules = new List<ModuleStep>();
        public List<Placement> placements = new List<Placement>();
        [Tooltip("6 sabit kapı kamera noktası; feast = görsel şölen.")]
        public List<CameraPoint> cameras = new List<CameraPoint>();
        public List<MarkerPoint> markers = new List<MarkerPoint>();

        [Header("Kompozisyon (kurucu S3)")]
        [Tooltip("Dekor içinde istila (duman kabuğu) oranı (Bölüm 8).")]
        [Range(0f, 1f)] public float invasionRatio;
        public List<ClusterRule> clusters = new List<ClusterRule>();
        public List<EdgeRule> edgeRules = new List<EdgeRule>();

        public string SceneName => $"{areaId}_{sceneSuffix}";

        public int ModuleCount
        {
            get
            {
                int n = 0;
                foreach (ModuleStep m in modules) if (!string.IsNullOrEmpty(m.moduleName)) n++;
                return n;
            }
        }
    }
}
