using UnityEngine;

namespace Beets
{
    /// <summary>Loose change. Walk over it.</summary>
    public class CoinPile : Interactable
    {
        public float coins;
        public override string Prompt => null;
        public override void Use() {}
        public override void Refresh() => gameObject.SetActive(!Flag);
        void Update()
        {
            if (G == null || G.InMenu || (G.Player.transform.position - transform.position).sqrMagnitude > 2.2f) return;
            Flag = true;
            G.Earn(coins);
            Sfx.Play("coin");
            Fx.Coins(transform.position, 8);
            gameObject.SetActive(false);
        }
    }
}
