using HarmonyLib;
using RimTalk.Prompt;
using Scriban.Runtime;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace RimtalkMoreMethod
{
    [HarmonyPatch(typeof(ScribanParser), "Render")]
    [HarmonyDebug]
    public static class Patch_ScribanParser_Render
    {
        /// <summary>
        /// Transpiler方法：正确插入MethodUtils导入
        /// </summary>
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> RenderPatch(
            IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            // ... 原有的匹配和插入代码 ...
            var codeMatcher = new CodeMatcher(instructions, generator)
            // 查找scriptObject变量声明
            .MatchStartForward(
                new CodeMatch(OpCodes.Newobj, typeof(ScriptObject).GetConstructor(Type.EmptyTypes)),
                new CodeMatch(OpCodes.Stloc_S),
                new CodeMatch(OpCodes.Ldloc_S)
            )
            // 调试点1：验证匹配成功
            .ThrowIfFalse("[RimtalkMoreMethod] 匹配失败", m =>
            {
                Log.Message($"[RimtalkMoreMethod] 匹配成功，位置: {m.Pos}");
                Log.Message($"[RimtalkMoreMethod] 当前指令: {m.Instruction.opcode} {m.Instruction.operand}");
                return true;
            })
            .ThrowIfInvalid("[RimtalkMoreMethod] 找不到补丁指定行")
            .Advance(2)
            // 调试点2：验证插入位置
            .ThrowIfFalse("[RimtalkMoreMethod] 插入位置错误", m =>
            {
                Log.Message($"[RimtalkMoreMethod] 准备在位置 {m.Pos} 插入");
                Log.Message($"[RimtalkMoreMethod] 插入前指令: {m.Instruction.opcode} {m.Instruction.operand}");
                return true;
            })
            // 加载scriptObject
            // 使用null filter和null renamer
            .InsertAndAdvance(
                new CodeInstruction(OpCodes.Ldloc_S, 4),
                new CodeInstruction(OpCodes.Ldtoken, typeof(MethodUtil)),
                new CodeInstruction(OpCodes.Call,
                    typeof(Type).GetMethod("GetTypeFromHandle", BindingFlags.Public | BindingFlags.Static)),
                new CodeInstruction(OpCodes.Ldnull),  // filter = null
                new CodeInstruction(OpCodes.Ldnull),  // renamer = null
                new CodeInstruction(OpCodes.Call,
                    typeof(ScriptObjectExtensions).GetMethod("Import",
                        new Type[] {
                            typeof(IScriptObject),
                            typeof(object),
                            typeof(MemberFilterDelegate),
                            typeof(MemberRenamerDelegate)
                        }))
            )
            .ThrowIfFalse("[RimtalkMoreMethod] 插入后验证失败", m =>
            {
                Log.Message($"[RimtalkMoreMethod] 插入完成，新位置: {m.Pos}");

                // 输出插入的指令（前50后100条）
                for (int i = -10; i < 0; i++)
                {
                    int pos = m.Pos + i;
                    if (pos >= 0)
                    {
                        var instr = m.Instructions()[pos];
                        Log.Message($"[RimtalkMoreMethod]   [{pos}] {instr.opcode} {instr.operand}");
                        if (instr.opcode == OpCodes.Call)
                        {
                            var method = instr.operand as MethodInfo;
                            if (method?.Name == "Import")
                            {
                                Log.Message($"[RimtalkMoreMethod] 找到Import调用: {method.DeclaringType?.Name}.{method.Name}");
                            }
                        }
                    }
                }
                return true;
            });
            Log.Message($"[RimtalkMoreMethod] 找到scriptObject导入，位置: {codeMatcher.Pos}");
            return codeMatcher.InstructionEnumeration();
        }

        private static bool MethodFilter(MemberInfo member)
        {
            // 排除返回void的方法
            if (member is MethodInfo mi)
            {
                Log.Message($"[RimtalkMoreMethod]   检查方法: {mi.Name}");
                Log.Message($"[RimtalkMoreMethod]   返回类型: {mi.ReturnType}");
                Log.Message($"[RimtalkMoreMethod]   参数: {mi.GetParameters().Length}");

                if (mi.ReturnType == typeof(void))
                {
                    return false;
                }
            }
            // 导入其他所有成员（非void方法、属性、字段等）
            return true;
        }
        private static string MethodRenamer(MemberInfo member)
        {
            // 返回成员原名
            return member.Name;
        }
    }
}
