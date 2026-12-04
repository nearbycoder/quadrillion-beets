using UnityEngine;

namespace Beets
{
    /// <summary>A tool on display: bought in the barn, or found out in the world when the price is zero.</summary>
    public class ToolShop : Interactable
    {
        public string tool;
        public int price;
        public GameObject tag3d;
        Vector3 p0;
        float t;
        void Awake() => p0 = transform.position;
        bool Owned => G.Tools.Contains(tool);
        public override string Prompt => Owned       ? null
                                         : price > 0 ? $"[E] Buy the {Upgrades.GroupById[tool].name}  -  {Money(price)}"
                                                     : $"[E] Take the {Upgrades.GroupById[tool].name}";
        public override void Refresh()
        {
            gameObject.SetActive(!Owned);
            if (tag3d) tag3d.SetActive(!Owned);
        }
        public override void Use()
        {
            if (Owned || price > 0 && !G.Pay(price)) return;
            G.GiveTool(tool);
            Refresh();
        }
        void Update()
        {
            if (price == 0)
            {
                t += Time.deltaTime;
                transform.position = p0 + Vector3.up * (.15f + Mathf.Sin(t * 2) * .08f);
                transform.Rotate(0, Time.deltaTime * 40, 0, Space.World);
            }
        }
    }
}
