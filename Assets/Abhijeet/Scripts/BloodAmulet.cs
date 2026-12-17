using UnityEngine;

namespace Blooddeep.Combat
{
    public sealed class BloodAmulet : MonoBehaviour
    {
        public const int Resistance = 30;
        public static int Reduce(int damage) =>
            damage <= 0 ? 0 : Mathf.Max(1, (damage * (100 - Resistance) + 50) / 100);

        public Texture2D Icon { get; private set; }
        SpriteRenderer pickup;
        Sprite pendant;
        Vector3 origin;

        void Awake()
        {
            // The floor drop and equipment badge share one pixel icon.
            string[] rows = {
                "..go.........og..",
                "..og.........go..",
                "...go.......og...",
                "...og.......go...",
                "....go.....og....",
                ".....go...og.....",
                "......gogog......",
                ".......gwg.......",
                "......ogwgo......",
                ".....ogrbrgo.....",
                "....ogrwrrbgo....",
                "....gwrrrbbog....",
                "....ogrrrbbgo....",
                ".....ogrbbgo.....",
                "......ogbgo......",
                ".......ogo.......",
                "........g........"
            };
            Icon = new Texture2D(17,17,TextureFormat.RGBA32,false)
                { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
            for(int y=0;y<17;y++)
            for(int x=0;x<17;x++)
            {
                Color32 color = rows[y][x] switch {
                    'g' => new Color32(255,199,92,255),
                    'o' => new Color32(80,37,24,255),
                    'w' => new Color32(255,245,215,255),
                    'r' => new Color32(233,23,54,255),
                    'b' => new Color32(108,1,34,255),
                    _ => new Color32(0,0,0,0)
                };
                Icon.SetPixel(x,16-y,color);
            }
            Icon.Apply(false,true);
        }

        public void Drop(Vector3 position, SpriteRenderer owner)
        {
            origin = position;
            pendant = Sprite.Create(Icon,new Rect(0,0,17,17),new Vector2(.5f,.5f),13);
            pickup = new GameObject("Bride's Blood Amulet").AddComponent<SpriteRenderer>();
            pickup.sharedMaterial = owner.sharedMaterial;
            pickup.sortingLayerID = owner.sortingLayerID;
            pickup.sortingOrder = owner.sortingOrder + 2;
            pickup.transform.position = position;
            pickup.sprite = pendant;
        }

        void Update()
        {
            if (pickup) pickup.transform.position = origin + Vector3.up * (.1f * Mathf.Sin(Time.time * 3));
        }

        public void Collect()
        {
            if (pickup) Destroy(pickup.gameObject);
        }

        void OnDestroy()
        {
            Collect();
            if (pendant) Destroy(pendant);
            if (Icon) Destroy(Icon);
        }
    }
}
