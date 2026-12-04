using UnityEngine;

namespace Beets
{
    public class Juice : Interactable
    {
        public override string Prompt => G.Finished ? "[E] Drink the beet juice again" : "[E] Drink the beet juice";
        public override void Use()
        {
            Sfx.Play("drink");
            Ending.Play();
        }
        void Update() => transform.Rotate(0, Time.deltaTime * 30, 0);
    }
}
