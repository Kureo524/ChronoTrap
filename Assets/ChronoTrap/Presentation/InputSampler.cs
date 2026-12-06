using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    /// <summary>
    /// Traduit le clavier/souris en InputFrame discrètes. C'est ICI, et seulement ici, que des
    /// flottants (position souris, Atan2) sont manipulés : la visée est quantifiée sur 256 angles
    /// avant d'entrer dans la simulation, donc aucun flottant ne traverse la frontière.
    ///
    /// Les appuis brefs (rewind) sont « verrouillés » jusqu'au prochain tick consommé : un appui
    /// plus court qu'un tick, ou fait pendant une frame sans tick, n'est jamais perdu.
    /// ZQSD et WASD sont acceptés tous les deux (AZERTY / QWERTY).
    /// </summary>
    public sealed class InputSampler
    {
        private bool _rewindLatched;

        /// <summary>À appeler à chaque frame (Update), même s'il n'y a pas de tick dans cette frame.</summary>
        public void Poll()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.LeftShift))
                _rewindLatched = true;
        }

        public void ClearLatches() { _rewindLatched = false; }

        public InputFrame BuildFrame(Camera cam, Vector2 playerWorldPos)
        {
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow);
            bool down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            int mx = (right ? 1 : 0) - (left ? 1 : 0);
            int my = (up ? 1 : 0) - (down ? 1 : 0);

            Vector3 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 d = (Vector2)mouse - playerWorldPos;
            int aim = Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) / (2f * Mathf.PI) * 256f) & 255;

            var buttons = InputButtons.None;
            if (Input.GetMouseButton(0)) buttons |= InputButtons.Fire;
            if (_rewindLatched) { buttons |= InputButtons.RewindPressed; _rewindLatched = false; }

            return new InputFrame(mx, my, aim, buttons);
        }
    }
}
