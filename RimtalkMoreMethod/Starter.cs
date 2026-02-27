using System;
using RimTalk.API;
using Verse;
namespace RimtalkMoreMethod
{
    [StaticConstructorOnStartup]
    public static class Starter
    {
        static Starter()
        {
            LongEventHandler.ExecuteWhenFinished(new Action(Starter.RegisterAll));  
        }
        private static void RegisterAll()
        {
            try
            {
                bool flag = typeof(RimTalkPromptAPI) == null;
                if (flag)
                {
                    return;
                }
            }
            catch
            {
                return;
            }
            Log.Message("[RimtalkMoreVar] Registering variables for Scriban engine...");
            Starter.Reg("m_fullThought", (Pawn pawn) => MoreVarUtil.GetThoughtsList(pawn), null);
            Starter.Reg("m_newThought", (Pawn pawn) => MoreVarUtil.GetNewThoughtsList(pawn), null);
            Starter.Reg("m_healthDifferent", (Pawn pawn) => MoreVarUtil.GetHediffList(pawn), null);
            Starter.Reg("m_healthDifferentNew", (Pawn pawn) => MoreVarUtil.GetHediffListNew(pawn), null);
            Starter.Reg("m_areas", (Pawn pawn) => MoreVarUtil.GetAreas(pawn), null);
            Starter.Reg("m_pain", (Pawn pawn) => MoreVarUtil.GetPain(pawn), null);
            Starter.Reg("m_role_CN", (Pawn pawn) => MoreVarUtil.GetRole_chinese(pawn), null);
            Starter.Reg("m_pawnList", (Map map) => MoreVarUtil.GetPawnList(map), null);
            Starter.Reg("m_animalList", (Map map) => MoreVarUtil.GetAnimalList(map), null);
            Starter.Reg("m_enemyList", (Map map) => MoreVarUtil.GetEnemyList(map), null);
            Starter.Reg("m_test", (Map map) => MoreVarUtil.GetTest(map), null);
        }
        private static void Reg(string name, Func<Pawn, string> provider, string desc = null)
        {
            RimTalkPromptAPI.RegisterPawnVariable("More_Var", name, provider, desc, 100);
        }
        private static void Reg(string name, Func<Map, string> provider, string desc = null)
        {
            RimTalkPromptAPI.RegisterEnvironmentVariable("More_Var", name, provider, desc, 100);
        }
        private const string ModId = "RimtalkMoreVar_id";
    }
}
