using UnityEngine;

namespace Beets
{
    /// <summary>Something the player can look at and press E on.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string uid; // stable name used in save flags
        public virtual float Range => 3.1f;
        public abstract string Prompt { get; }
        public abstract void Use();
        public virtual void HoldUse() {}
        /// <summary>Put the object into the state the current save says it should be in.</summary>
        public virtual void Refresh() {}
        protected Game G => Game.I;
        public bool Flag
        {
            get => G.Flags.Contains(uid);
        protected
            set {
                if (value)
                    G.Flags.Add(uid);
                else
                    G.Flags.Remove(uid);
            }
        }
        protected Transform Part(string n) => Parts.Find(transform, n);
        protected static string Money(float c) => Hud.Money(c);
    }
}
