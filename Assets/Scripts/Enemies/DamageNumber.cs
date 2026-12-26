using UnityEngine;

namespace Swordigo.Enemies
{
    public class DamageNumber : MonoBehaviour
    {
        private float life = 0.78f;
        private Vector3 vel;
        private TextMesh tm;

        public static void Spawn(Vector3 pos, int amount, Color color)
        {
            var go = new GameObject("DmgNum");
            go.transform.position = pos + new Vector3(Random.Range(-0.2f, 0.2f), 1.4f, -0.8f);
            var dn = go.AddComponent<DamageNumber>();
            dn.tm = go.AddComponent<TextMesh>();
            dn.tm.text = amount.ToString();
            dn.tm.fontSize = 48;
            dn.tm.characterSize = 0.14f;
            dn.tm.anchor = TextAnchor.MiddleCenter;
            dn.tm.alignment = TextAlignment.Center;
            dn.tm.fontStyle = FontStyle.Bold;
            dn.tm.color = color;
            dn.vel = new Vector3(Random.Range(-0.6f, 0.6f), 2.8f, 0f);
        }

        private void Update()
        {
            life -= Time.deltaTime;
            transform.position += vel * Time.deltaTime;
            vel.y -= 4.5f * Time.deltaTime;
            if (tm != null)
            {
                Color c = tm.color;
                c.a = Mathf.Clamp01(life / 0.45f);
                tm.color = c;
            }
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
