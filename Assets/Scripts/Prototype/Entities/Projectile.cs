using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 弹道：御攻/缚灵的追踪弹。命中结算五行克制伤害；缚灵弹附加减速。
    /// 灰盒直接 Instantiate（TODO 正式版对象池，策划案 §12.3 禁止波内动态实例化）。
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private Enemy target;
        private float damage;
        private Element element;
        private bool isSlow;
        private float splashRadius;   // 荡魔溅射半径（0=无溅射）
        private float speed = 8f;

        /// <summary>创建并发射一枚弹道（splashRadius>0 时命中对周围妖物溅射）</summary>
        public static Projectile Create(Vector3 origin, Enemy target, SpiritBeast owner, bool slow, float splashRadius = 0f)
        {
            var go = new GameObject("Projectile");
            go.transform.position = origin;
            var pr = go.AddComponent<Projectile>();
            pr.target = target;
            pr.damage = owner.AttackPower;
            pr.element = owner.Data.element;
            pr.isSlow = slow;
            pr.splashRadius = splashRadius;

            // 灰盒视觉：小圆点，元素色，缚灵弹更蓝
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PrototypeAssets.Circle;
            sr.color = slow ? new Color(0.4f, 0.7f, 1f) : ElementUtil.GetColor(pr.element);
            sr.sortingOrder = 15;
            go.transform.localScale = Vector3.one * 0.22f;
            return pr;
        }

        /// <summary>追踪目标：目标死亡则直飞消散；命中结算伤害与减速</summary>
        private void Update()
        {
            // 目标已死：直飞一小段后消散
            if (target == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 to = target.transform.position - transform.position;
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step + 0.15f)
            {
                // 命中：结算伤害；缚灵弹附加减速（策划案 §4.5）
                target.TakeDamage(damage, element);
                if (isSlow) target.ApplySlow(Balance.SlowFactor, Balance.SlowDuration);
                // 荡魔溅射：半径内其他妖物同额伤害（倒序遍历，击杀即时移出 ActiveEnemies）
                if (splashRadius > 0f)
                {
                    EffectFactory.SweepRing(transform.position, element);
                    float r2 = splashRadius * splashRadius;
                    var enemies = GameManager.Instance.ActiveEnemies;
                    for (int i = enemies.Count - 1; i >= 0; i--)
                    {
                        var e = enemies[i];
                        if (e == null || e == target) continue;
                        if ((e.transform.position - transform.position).sqrMagnitude <= r2)
                            e.TakeDamage(damage, element);
                    }
                }
                Destroy(gameObject);
                return;
            }
            transform.position += to.normalized * step;
        }
    }
}
