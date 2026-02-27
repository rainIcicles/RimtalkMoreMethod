using HarmonyLib;
using RimTalk.Data;
using RimTalk.Service;
using RimTalk.Util;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Verse;
using Verse.Noise;

namespace RimtalkMoreMethod
{

    public static class MoreVarUtil
    {
        private static readonly Dictionary<Pawn, HashSet<string>> LastSituationalThought = new();
        /// <summary>
        /// 获取pawn的所有心情想法及其心情影响,根据心情影响由高到低进行排序并输出
        /// </summary>
        public static string GetThoughtsList(Pawn pawn)
        {
            if (pawn?.needs?.mood?.thoughts == null)
            {
                return "Error:没有pawn.needs.mood.thoughts";

            }
            var thoughtList = new List<Thought>();
            pawn?.needs?.mood?.thoughts?.GetAllMoodThoughts(thoughtList);
            var thoughtsAndMood = thoughtList
                .GroupBy(t => t.def.defName)
                .ToDictionary(g => g.First(), g => g.Sum(t => t.MoodOffset()))
                .OrderByDescending(kv => kv.Value);

            var positive = new List<string>();
            var negative = new List<string>();
            var result = new StringBuilder();
            foreach (var t in thoughtsAndMood)
            {
                //跳过没有名字的想法
                if ((t.Key.LabelCap == null) || (t.Key.LabelCap == "")) continue;
                //跳过心情值为0的想法
                if (t.Value.ToStringWithSign() == "0") continue;
                if (t.Value > 0) positive.Add($"{t.Key.LabelCap}({t.Value.ToStringWithSign()})");
                else negative.Insert(0, $"{t.Key.LabelCap}({t.Value.ToStringWithSign()})");
            }
            if (positive.Count > 0) result.AppendLine($"积极: {String.Join(",", positive)}");
            if (negative.Count > 0) result.AppendLine($"消极: {String.Join(",", negative)}");
            return result.ToString();
        }
        
        /// <summary>
        /// 获取pawn相比起上一次调用本方法时，新增的想法
        /// </summary>
        public static string GetNewThoughtsList(Pawn pawn)
        {
            
            if (pawn?.needs?.mood?.thoughts == null)
            {
                return "Error:没有pawn.needs.mood.thoughts";

            }
            var thoughtList = new List<Thought>();
            pawn?.needs?.mood?.thoughts?.GetAllMoodThoughts(thoughtList);
            var thoughtsAndMood = thoughtList
                .GroupBy(t => t.def.defName)
                .ToDictionary(g => g.First(), g => g.Sum(t => t.MoodOffset()))
                .OrderByDescending(kv => kv.Value);
            //获取pawn这一次使用本方法时的想法名哈希集合
            var currentThoughtHashSet = new HashSet<string>();
            foreach (var thought in thoughtList)
            {
                if (thought is Thought_Situational) currentThoughtHashSet.Add(thought.LabelCap);
            }
            //获取pawn上一次使用本方法时的想法名哈希集合
            if (!LastSituationalThought.TryGetValue(pawn, out var previousThoughtHashSet))
            {
                previousThoughtHashSet = new HashSet<string>();
                LastSituationalThought[pawn] = previousThoughtHashSet;
            }
            //寻找列表中新想法
            var newThought = currentThoughtHashSet.Except(previousThoughtHashSet).ToList();
            

            LastSituationalThought[pawn] = currentThoughtHashSet;
            if (newThought.Count > 0)
                return $"新增: {String.Join(",", newThought)}";
            return "";

        }

        /// <summary>
        /// 获取pawn的Health different列表
        /// </summary>
        public static string GetHediffList(Pawn pawn)
        {

            var hediffs = (IEnumerable<Hediff>)VisibleHediffsMethod.Invoke(null, [pawn, false]);
            var healthListNameToPart = hediffs
                .GroupBy(h => h.def, h => h.Part?.Label ?? "全身")
                .ToDictionary(
                    g => g.Key,
                    g => GetMergedPartName([.. g])
                    );
            var hediffListPartToName = new Dictionary<string, List<string>>();
            foreach (var h in healthListNameToPart)
            {
                foreach (var part in h.Value)
                {
                    if (!hediffListPartToName.ContainsKey(part)) hediffListPartToName[part] = [];
                    hediffListPartToName[part].Add(h.Key.label);
                }
            }

            var result = new StringBuilder();
            foreach (var p in hediffListPartToName)
            {
                result.AppendLine($"{p.Key}: {string.Join(",", p.Value)}");
            }
            return result.ToString() ?? "error：null";
        }
        /// <summary>
        /// 获取pawn的Health different列表
        /// </summary>
        public static string GetHediffListNew(Pawn pawn)
        {

            var hediffs = (IEnumerable<Hediff>)VisibleHediffsMethod.Invoke(null, [pawn, false]);
            var healthListNameToPart = hediffs
                .GroupBy(h => h.LabelCap, h => h.Part?.Label ?? "全身")
                .ToDictionary(
                    g => g.Key,
                    g => GetMergedPartName([.. g])
                    );
            var hediffListPartToName = new Dictionary<string, List<string>>();
            foreach (var h in healthListNameToPart)
            {
                foreach (var part in h.Value)
                {
                    if (!hediffListPartToName.ContainsKey(part)) hediffListPartToName[part] = [];
                    hediffListPartToName[part].Add(h.Key);
                }
            }

            var result = new StringBuilder();
            foreach (var p in hediffListPartToName)
            {
                result.AppendLine($"{p.Key}: {string.Join(",", p.Value)}");
            }
            return result.ToString() ?? "error：null";
        }

        /// <summary>
        /// 返回角色的pain值，即角色当前的疼痛程度百分比，数值越大表示疼痛越严重
        /// </summary>
        public static string GetPain(Pawn pawn)
        {
            var pain = pawn?.health?.hediffSet?.PainTotal;
            //返回百分数形式的pain值，不保留小数，如果pain没有值则返回错误提示
            return pain.HasValue ? $"{(pain.Value * 100).ToString("F0")}%": "Error:没有pawn.health.hediffSet.PainTotal";
        }
        /// <summary>
        /// 获取pawn所在坐标的所有活动区列表
        /// </summary>
        public static string GetAreas(Pawn pawn)
        {
            var result = new List<string>();
            foreach (var a in pawn.Map.areaManager.AllAreas)
            {
                if (a.ActiveCells.Contains(pawn.PositionHeld))
                    result.Add(a.Label);
            }
            return string.Join(",",result);
        }
        public static string GetTest(Map map)
        {
            return map.mapPawns.AllPawns.Count().ToString();
        }
        public static string GetPawnList(Map map)
        {
            var result = new List<string>();
            //先列出我方角色，按照角色类型分类，角色类型内按照人形和非人形分开，人形列出名字，非人形列出种类和数量
            var ourPawnsGroupByRole = map.mapPawns.AllPawns
                .Where(p => p?.HomeFaction?.IsPlayer??false)
                .GroupBy(p => p.GetRole_chinese() ?? "无类型");
            if (ourPawnsGroupByRole.Count() > 0)
            {
                result.Add($"{Faction.OfPlayer.Name}：");
                result.Add(string.Join(
                    "\u000a",
                    ourPawnsGroupByRole.Select(g => $"  - {g.Key}: {String.Join(",", GetPawnsString(g.ToList(),true))}")
                    ));
            }
            else { result.Add($"{Faction.OfPlayer.Name}：无角色"); }

            //其他角色按照角色类型分类，角色类型内按照派系分类，派系内人形和非人形分开，人形列出名字，非人形列出种类和数量
            //只列出可选，未销毁，可在搜索栏显示，不处于迷雾内且对玩家可见的角色，基本模仿地图搜索的过滤条件
            //跳过无类型的角色，这部分主要是野生动物，转移到GetAnimalList方法中进行处理
            var otherPawnsGroupByRole = map.mapPawns.AllPawns
                    .Where(p =>
                    !(p?.HomeFaction?.IsPlayer ?? false) &&
                    p.def.selectable &&
                    !p.Destroyed &&
                    p.def.showInSearch &&
                    !(p?.PositionHeld.Fogged(p.MapHeld) ?? true) && 
                    ThingIsVisibleToPlayer(p) &&
                    p.GetRole_chinese() != null
                    )
                    .GroupBy(p => p.GetRole_chinese());
            foreach (var g in otherPawnsGroupByRole)
            {
                List<string> thisRoleGroups = new();
                thisRoleGroups.Add($"{g.Key}: ");
                var pawnsGroupByFaction = g
                    .GroupBy(p => p?.HomeFaction?.Name ?? "无派系");
                foreach (var g2 in pawnsGroupByFaction)
                {
                    if (g2.Count() <= 20)
                        thisRoleGroups.Add($"  - {g2.Key}: {string.Join(",", GetPawnsString(g2.ToList(), true))}");
                    else
                        thisRoleGroups.Add($"  - {g2.Key}: {string.Join(",", GetPawnsString(g2.ToList()))}");
                }
                result.Add(string.Join("\u000a",thisRoleGroups));
            }
            return string.Join("\u000a",result);
        }
        /// <summary>
        /// 获取地图上无派系的动物列表，按照种类和数量进行分类统计，并返回一个字符串列表，每个元素包含种类和数量信息
        /// </summary>
        /// <param name="map"></param>
        /// <returns></returns>
        public static string GetAnimalList(Map map)
        {
            var result = GetPawnsString
                (
                    map.mapPawns.AllPawns
                    .Where
                    (
                        p =>
                        p?.RaceProps?.Animal ?? false &&
                        p?.HomeFaction == null
                    )
                    .ToList()
                );
            return $"野生动物: {String.Join(",", result)}";
        }
        
        /// <summary>
        /// 获取地图上敌方派系的成员列表，按照种类和数量进行分类统计，并返回一个字符串列表，每个元素包含种类和数量信息
        /// </summary>
        /// <param name="map"></param>
        /// <returns></returns>
        public static string GetEnemyList(Map map)
        {
            var enemyGroup = map.mapPawns.AllPawns
                .Where
                (
                    p =>
                    !(p?.HomeFaction?.IsPlayer ?? false) &&
                    p.def.selectable &&
                    !p.Destroyed &&
                    p.def.showInSearch &&
                    !(p?.PositionHeld.Fogged(p.MapHeld) ?? true) &&
                    ThingIsVisibleToPlayer(p) &&
                    p.IsEnemy()
                )
                .ToList()
                .GroupBy(p => p?.HomeFaction?.Name ?? "无派系");
            List<String> result = new();
            foreach (var g in enemyGroup)
            {
                result.Add($"{g.Key}: {String.Join("\u000a", GetPawnsString(g.ToList(),true))}");
            }
            return $"敌人: {String.Join("\u000a", result)}";
        }
        /// <summary>
        /// 获取角色的地图角色中文名称
        /// </summary>
        /// <param name="pawn"></param>
        /// <param name="includeFaction"></param>
        /// <returns></returns>
        public static string GetRole_chinese(this Pawn pawn, bool includeFaction = false)
        {
            if (pawn == null) return null;
            if (pawn.IsPrisoner) return "囚犯";
            if (pawn.IsSlave) return "奴隶";
            if (pawn.IsEnemy())
            {
                return includeFaction && pawn.Faction != null ? $"{pawn.Faction.Name}派系敌人" : "敌人";
            }

            if (pawn.IsVisitor())
                return includeFaction && pawn.Faction != null ? $"{pawn.Faction.Name}派系访客" : "访客";
            if (pawn.IsQuestLodger()) return "借住者";
            if (pawn.IsQuestHelper()) return "协助者";
            if (pawn.RaceProps.IsMechanoid && (pawn?.Faction?.IsPlayer??false))
                return "我方机械体";
            if (pawn.RaceProps.Animal && (pawn?.Faction?.IsPlayer ?? false))
                return "我方动物";
            if (pawn.IsFreeColonist) 
                return  pawn.GetMapRole() == MapRole.Invading ? "进攻方" : Faction.OfPlayer.def.pawnSingular;
            return null;
        }
        /// <summary>
        /// 接收一个字符串列表，合并左右身体部位的名称，并返回合并后的列表。
        /// </summary>
        private static List<string> GetMergedPartName(List<string> partList)
        {
            var result = new List<string>(partList);
            for(int p0 = 0;p0<result.Count;p0++)
            {
                string searchTarget = "";
                if (result[p0].StartsWith("左"))
                    searchTarget = "右" + result[p0].Substring(1);
                if (result[p0].StartsWith("右"))
                    searchTarget = "左" + result[p0].Substring(1);
                if (searchTarget != "")
                {
                    for (int p1 = p0 + 1; p1 < result.Count; p1++)
                    {
                        if (result[p1] == searchTarget)
                        {
                            result[p0] = "双" + result[p0].Substring(1);
                            result.RemoveAt(p1);
                            break;
                        }
                    }
                }
            }
            return result;
        }
        /// <summary>
        /// 接收一个pawn列表，合并显示列表内的机械体与动物，追加显示人类的性别与年龄，返回字符串列表。
        /// </summary>
        private static List<string> GetPawnsString(List<Pawn> allPawns,bool detail = false)
        {
            var result = new List<string>();
            if (detail)

                result.AddRange(allPawns
                    .Where(p => p.RaceProps.Humanlike)
                    .Select(p => $"{p.LabelShort}({p.gender.GetLabel()},{p.ageTracker.AgeBiologicalYears}岁)"));
            else
                result.AddRange(allPawns
                        .Where(p => p.RaceProps.Humanlike)
                        .GroupBy(p => p.KindLabel)
                    .Select(g => $"{g.Key} x{g.Count()}"));
            result.AddRange(allPawns
                .Where(p => (p.RaceProps.Animal || p.RaceProps.IsMechanoid))
                .GroupBy(p => p.def.label)
                .Select(g => $"{g.Key} x{g.Count()}"));
            return result;
        }
        /// <summary>
        /// Dialog_MapSearch类拷贝过来的方法，用于判断一个Thing是否对玩家可见。
        /// </summary>
        /// <param name="thing"></param>
        /// <returns></returns>
        private static bool ThingIsVisibleToPlayer(Thing thing)
        {
            if (DebugSettings.searchIgnoresRestrictions)
            {
                return true;
            }
            Pawn pawn = thing as Pawn;
            if (pawn != null && pawn.IsHiddenFromPlayer())
            {
                return false;
            }
            IThingHolder parentHolder = thing.ParentHolder;
            if (parentHolder != null)
            {
                Pawn_InventoryTracker pawn_InventoryTracker = parentHolder as Pawn_InventoryTracker;
                if (pawn_InventoryTracker != null && pawn_InventoryTracker.pawn.IsHiddenFromPlayer())
                {
                    return false;
                }
                Pawn_EquipmentTracker pawn_EquipmentTracker = parentHolder as Pawn_EquipmentTracker;
                if (pawn_EquipmentTracker != null && pawn_EquipmentTracker.pawn.IsHiddenFromPlayer())
                {
                    return false;
                }
                Pawn_ApparelTracker pawn_ApparelTracker = parentHolder as Pawn_ApparelTracker;
                if (pawn_ApparelTracker != null && pawn_ApparelTracker.pawn.IsHiddenFromPlayer())
                {
                    return false;
                }
                Pawn_CarryTracker pawn_CarryTracker = parentHolder as Pawn_CarryTracker;
                if (pawn_CarryTracker != null && pawn_CarryTracker.pawn.IsHiddenFromPlayer())
                {
                    return false;
                }
            }
            return true;
        }

        private static readonly MethodInfo VisibleHediffsMethod = AccessTools.Method(typeof(HealthCardUtility), "VisibleHediffs", null, null);

    }
}
