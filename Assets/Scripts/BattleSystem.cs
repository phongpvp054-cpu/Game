using System;
using UnityEngine;

namespace BlockBlast
{
    /// <summary>Combat layer: 3 enemy lanes, station resources, ammo identities and HUD.</summary>
    public class BattleSystem : MonoBehaviour
    {
        [Serializable] private class Enemy { public string name; public int hp, maxHp, countdown; public int damage; public bool armor; }
        private Enemy[] enemies;
        private int stationHp, maxStationHp, ap, danger, combo;
        private int ammoCursor;
        public bool IsComplete { get; private set; }
        public event Action Won;
        public event Action Lost;
        public int AP => ap;
        public int StationHp => stationHp;

        public void Begin(int level)
        {
            maxStationHp = stationHp = 200;
            ap = Mathf.Max(12, 23 - level);
            danger = 0; combo = 1; IsComplete = false; ammoCursor = level - 1;
            enemies = level < 4
                ? new[] { Make("Goblin Thợ Mỏ", 120, 3, 18, false), Make("Dơi Đột Biến", 60, 2, 1, false) }
                : level < 8
                    ? new[] { Make("Slime Bọc Thép", 250, 4, 40, true), Make("Pháp Sư Băng", 150, 3, 25, false) }
                    : new[] { Make("Boss Mecha", 800, 5, 100, true), Make("Dơi Đột Biến", 60, 2, 1, false) };
        }
        private static Enemy Make(string name, int hp, int turn, int damage, bool armor) => new Enemy
        {
            name = name,
            hp = hp,
            maxHp = hp,
            countdown = turn,
            damage = damage,
            armor = armor
        };
        public AmmoType NextAmmo() { AmmoType value = (AmmoType)(ammoCursor % 8); ammoCursor++; return value; }
        public void SpendAction()
        {
            if (IsComplete) return;
            ap--; danger = Mathf.Min(100, danger + 8);
            foreach (Enemy e in enemies) if (e.hp > 0 && --e.countdown <= 0) { stationHp -= e.damage; e.countdown = e.name.Contains("Dơi") ? 2 : e.name.Contains("Boss") ? 5 : 3; }
            if (stationHp <= 0 || ap <= 0) { IsComplete = true; Lost?.Invoke(); }
        }
        public void Fire(AmmoType ammo)
        {
            if (IsComplete) return;
            combo = Mathf.Min(8, combo + 1);
            if (ammo == AmmoType.Recovery) { stationHp = Mathf.Min(maxStationHp, stationHp + 50); ap += 3; return; }
            int damage = ammo == AmmoType.ArmorPiercing ? 80 : ammo == AmmoType.Frost ? 40 : ammo == AmmoType.Emp ? 45 : ammo == AmmoType.Acid ? 25 : ammo == AmmoType.BlackHole ? 100 : ammo == AmmoType.Cluster ? 25 : 30;
            foreach (Enemy e in enemies) if (e.hp > 0) { int dealt = ammo == AmmoType.Cluster || ammo == AmmoType.Emp ? damage : damage * combo; if (e.armor && ammo != AmmoType.ArmorPiercing && ammo != AmmoType.Acid) dealt /= 2; e.hp -= dealt; if (ammo == AmmoType.Frost) e.countdown += 3; }
            bool alive = false; foreach (Enemy e in enemies) alive |= e.hp > 0;
            if (!alive) { IsComplete = true; Won?.Invoke(); }
        }
    }
}
