using UnityEngine;

namespace BlockBlast
{
    public static class CampaignProgress
    {
        private const string UnlockedKey = "MonkeyCrush.UnlockedLevel";
        private const string CompletedKey = "MonkeyCrush.CompletedLevel.";

        public static int GetUnlockedLevel(int totalLevels) =>
            Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, Mathf.Max(1,totalLevels));

        public static bool IsCompleted(int level) => PlayerPrefs.GetInt(CompletedKey + level, 0) == 1;

        public static int CountCompleted(int totalLevels)
        {
            int count = 0;
            for (int level = 1; level <= totalLevels; level++) if (IsCompleted(level)) count++;
            return count;
        }

        public static void RecordWin(int level, int totalLevels)
        {
            if (level < 1 || level > totalLevels) return;
            PlayerPrefs.SetInt(CompletedKey + level, 1);
            int next = Mathf.Min(level + 1,totalLevels);
            PlayerPrefs.SetInt(UnlockedKey,Mathf.Max(GetUnlockedLevel(totalLevels),next));
            PlayerPrefs.Save();
        }
    }
}
