using HarmonyLib;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace MycoModList.Patches;

[HarmonyPatch(typeof(StartMenu))]
[HarmonyPatch("Update")]
public class StartMenuUpdateTranspiler
{
    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator il)
    {
        var codes = new List<CodeInstruction>(instructions);

        for (int i = 0; i < codes.Count; i++)
        {
            if (codes[i].opcode == OpCodes.Beq || codes[i].opcode == OpCodes.Beq_S)
            {
                var label = (Label)codes[i].operand;

                var newInstructions = new List<CodeInstruction>
                {
                    new CodeInstruction(OpCodes.Call,
                        AccessTools.Method(typeof(StartMenuUpdateTranspiler), nameof(IsEditingConfigValue))),
                    new CodeInstruction(OpCodes.Brtrue, label)
                };

                codes.InsertRange(i + 1, newInstructions);
                break;
            }
        }

        return codes;
    }

    public static bool IsEditingConfigValue() { return StartMenuPatch.IsEditingConfigValue(); }
}