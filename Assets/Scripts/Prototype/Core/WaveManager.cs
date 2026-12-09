using System.Collections.Generic;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// 波次刷怪：按策划案 §4.2 构建 10 波（第 5 波精英、第 10 波首领），波内按间隔刷出。
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        /// <summary>本波刷怪队列是否已全部刷完</summary>
        public bool IsSpawnComplete { get; private set; }

        private readonly Queue<Enemy.Grade> spawnQueue = new Queue<Enemy.Grade>();
        private float spawnTimer;
        private int waveNumber;
        private int spawnCounter;   // 波内累计刷怪数（左右入口交替用）

        /// <summary>开始指定波次：构建刷怪队列（数量与构成按波次规则）</summary>
        public void StartWave(int wave)
        {
            waveNumber = wave;
            spawnQueue.Clear();
            IsSpawnComplete = false;
            spawnTimer = 0f;
            spawnCounter = 0;

            // 波次构成：普通波 4+n 只；精英波（5）含 2 精英；首领波（10）含 1 首领
            int normalCount = Balance.EnemyBaseCount + wave;
            if (wave == Balance.EliteWave) normalCount -= 2;
            if (wave == Balance.BossWave) normalCount -= 3;

            for (int i = 0; i < normalCount; i++) spawnQueue.Enqueue(Enemy.Grade.Normal);
            if (wave == Balance.EliteWave)
            {
                spawnQueue.Enqueue(Enemy.Grade.Elite);
                spawnQueue.Enqueue(Enemy.Grade.Elite);
            }
            if (wave == Balance.BossWave) spawnQueue.Enqueue(Enemy.Grade.Boss);
        }

        /// <summary>按刷怪间隔出队：波内剩余时按间隔生成妖物</summary>
        private void Update()
        {
            if (IsSpawnComplete) return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;

            if (spawnQueue.Count == 0)
            {
                // 队列清空：等待 GameManager 转入清场状态
                IsSpawnComplete = true;
                return;
            }

            spawnTimer = Balance.SpawnInterval;
            SpawnEnemy(spawnQueue.Dequeue());
        }

        /// <summary>生成一只妖物：构建 GO → 属性初始化 → 注册到 GameManager</summary>
        private void SpawnEnemy(Enemy.Grade grade)
        {
            var go = new GameObject("Enemy_W" + waveNumber);
            var sr = go.AddComponent<SpriteRenderer>();
            // 按分级选贴图（策划案 §4.2 普通/精英/首领）；体型缩放由 Enemy.Init 统一处理
            var assets = PrototypeAssets.Instance;
            // 优先取走路首帧（帧动画），缺失回退静态单图
            string key = grade == Enemy.Grade.Boss ? "yaowang" : grade == Enemy.Grade.Elite ? "yaojing" : "yao";
            var frames = PrototypeAssets.GetBeastFrames(key);
            Sprite frameSprite = frames != null && frames.walk != null && frames.walk.Length > 0 ? frames.walk[0] : null;
            sr.sprite = frameSprite != null ? frameSprite
                      : grade == Enemy.Grade.Boss ? (assets.yaowang != null ? assets.yaowang : assets.yao)
                      : grade == Enemy.Grade.Elite ? (assets.yaojing != null ? assets.yaojing : assets.yao)
                      : assets.yao;
            sr.sortingOrder = 10;
            var enemy = go.AddComponent<Enemy>();

            // HP 公式（策划案 §12.1）：基础 × 波次成长 × 分级倍率
            float hp = Balance.EnemyBaseHp * Mathf.Pow(Balance.EnemyHpGrowth, waveNumber - 1);
            hp *= grade == Enemy.Grade.Boss ? Balance.EnemyBossHpMult
                 : grade == Enemy.Grade.Elite ? Balance.EnemyEliteHpMult : 1f;

            // 元素按波次轮换（金木土水火），供五行克制结算
            Element element = (Element)((waveNumber - 1) % 5);

            // 左右入口交替刷怪（上方双界隙），汇合后共用中路
            int branch = spawnCounter++ % 2;

            // 近战伤害随波次成长（同 HP 成长系数），用于反击拦截它的防御型灵兽/神兽
            enemy.Init(hp, element, grade, Balance.EnemyAttack * Mathf.Pow(Balance.EnemyHpGrowth, waveNumber - 1), branch);
            GameManager.Instance.RegisterEnemy(enemy);
        }
    }
}
