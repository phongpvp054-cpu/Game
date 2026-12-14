using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace BlockBlast
{
    // Measurements for the authored Monkey Crush campaign. Route = initial monkey columns.
    public sealed class BoardMeasure
    {
        public int cells, locked, routes, blockedRoute, hits, swaps, matches, targets;
        public double Space => (cells - locked) / (double)cells;
        public double Route => (routes - blockedRoute) / (double)routes;
        public double Move => matches / (double)swaps;
        public double Map => (Space + Route + Move) / 3;
        public int Work => targets + hits;
        public double Difficulty(int moves, double spawn) => Work / (Work + moves * Map * spawn);

        public static int Color(int v) => v >= 1 && v <= 8 ? v :
            v >= 18 && v < 42 ? (v - 18) % 8 + 1 : 0;

        public BoardMeasure(LevelDefinition level)
        {
            int w = level.boardWidth, h = level.boardHeight;
            targets = level.targetRockets;
            cells = w * h;
            int[,] b = new int[w,h];
            for (int x = 0; x < w; x++)
            {
                int top = -1;
                for (int y = h-1; y >= 0; y--)
                {
                    int v = level.GetGridCode(x,y);
                    b[x,y] = Color(v);
                    if (v == 9) { top = y; routes += h; }
                    if (v != 10 && v != 13 && v != 15) continue;
                    locked++;
                    if (top < 0) continue;
                    blockedRoute++;
                    if (y >= 1) hits += v == 10 ? 3 : v == 15 ? 2 : 1;
                }
            }
            int Run(int x,int y,int dx,int dy)
            {
                int count = 0, color = b[x,y];
                for (int i=x+dx, j=y+dy; i>=0 && j>=0 && i<w && j<h && b[i,j]==color; i+=dx,j+=dy) count++;
                return count;
            }
            bool Match(int x,int y) => Run(x,y,1,0)+Run(x,y,-1,0)>=2 || Run(x,y,0,1)+Run(x,y,0,-1)>=2;
            void Count(int x,int y,int i,int j)
            {
                if (i>=w || j>=h || b[x,y]==0 || b[i,j]==0) return;
                swaps++;
                int a=b[x,y], z=b[i,j];
                if (a==z) return;
                b[x,y]=z; b[i,j]=a;
                if (Match(x,y) || Match(i,j)) matches++;
                b[x,y]=a; b[i,j]=z;
            }
            for(int x=0;x<w;x++) for(int y=0;y<h;y++)
            {
                Count(x,y,x+1,y);
                Count(x,y,x,y+1);
            }
        }
    }

    // Local opt-in playtests only. No account identifiers or network calls.
    public static class LevelStudy
    {
        const string Key="MonkeyCrush.LocalStudy";
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key,0)==1;
            set
            {
                if(!value) Reset();
                PlayerPrefs.SetInt(Key,value?1:0);
                PlayerPrefs.Save();
            }
        }
        public static string FilePath => Path.Combine(Application.persistentDataPath,"MonkeyCrush-plays.csv");
        public const string Header="utc,session,level,version,result,budget,used,left,remaining,seconds,boosters,N,A,C,R";
        static string session,version;
        static int level,budget,used,boosters,n,a,c,r;
        static double elapsed;
        public static bool Active => level>0;
        public static string Version(LevelDefinition l) => Hash128.Compute(JsonUtility.ToJson(l)).ToString();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { level=0;session=null; }
        public static void Begin(GameManager gm)
        {
            if (!Enabled || gm.CurrentLevel==null) return;
            session ??= Guid.NewGuid().ToString("N");
            version=Version(gm.CurrentLevel);
            level=gm.CurrentRound; budget=gm.MovesRemaining;
            elapsed=0; used=boosters=n=a=c=r=0;
        }
        public static void Tick(float dt) { if(Active) elapsed+=dt; }
        public static void Move() { if(Active) used++; }
        public static void Booster() { if(Active) boosters++; }
        public static void Refill(bool fresh,bool cascade,bool below)
        {
            if(!Active)return;
            n++; if(fresh)a++; if(cascade)c++; if(below)r++;
        }
        public static void Finish(GameManager gm,string result)
        {
            if(!Active)return;
            int previous=level;
            level=0;
            if(!Enabled)return;
            try
            {
                string row=string.Join(",",DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture),session,previous,version,
                    result,budget,used,gm.MovesRemaining,gm.RemainingRockets,elapsed.ToString("F2",CultureInfo.InvariantCulture),boosters,n,a,c,r);
                File.AppendAllText(FilePath,(File.Exists(FilePath)?"":Header+"\n")+row+"\n");
            }
            catch(Exception ex){ Debug.LogWarning("Playtest CSV: "+ex.Message); }
        }
    }
}
