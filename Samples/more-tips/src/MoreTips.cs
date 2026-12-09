using HarmonyLib;
using NeonDystopia.Core;
using NeonDystopia.Modding;
using NeonDystopia.Players;
using NeonDystopia.UI;
using TMPro;
using UnityEngine;

namespace MoreTips
{
    public sealed class MoreTipsMod : INeonMod
    {
        public void OnLoaded(ModContext context)
        {
            context.RegisterChatCommand(new TipCommand());
            new Harmony(context.HarmonyId).PatchAll(typeof(MoreTipsMod).Assembly);
        }
    }

    internal static class Tips
    {
        // Text is in Localization/<lang>.json.
        private static readonly string[] Ours =
        {
            "more-tips.stamina",
            "more-tips.lights",
            "more-tips.revive",
            "more-tips.leftovers",
        };

        public static string Pick()
        {
            string key;
            if (Random.value < 0.3f)
            {
                key = Ours[Random.Range(0, Ours.Length)];
            }
            else
            {
                int floor = RunStatsTracker.Instance != null ? RunStatsTracker.Instance.FloorReached : 0;
                key = DeathTips.PickKey(floor, Random.value, Random.value);
            }
            return L.Get("tips.format", L.Get(key));
        }
    }

    internal sealed class TipCommand : IChatCommand
    {
        public string Name => "tip";
        public string Usage => "/tip - shows a random tip";

        public void Execute(string[] args)
        {
            ChatManager.DisplayLocalMessage(new ChatMessage
            {
                sender = "More Tips",
                content = Tips.Pick(),
                type = ChatMessage.MessageType.System,
                timestamp = Time.time,
            });
        }
    }

    // When achievements are off (and any mod with code turns them off), the death screen shows that in place of
    // the tip. Put a tip back under it.
    [HarmonyPatch(typeof(DeadMenuBinding), "DisplayTip")]
    internal static class DeathScreenTip
    {
        private static void Postfix(TextMeshProUGUI ___tipText)
        {
            if (___tipText == null) return;
            if (RunIntegrity.AssistedThisRun || RunIntegrity.ModsBlockAchievements)
                ___tipText.text += "\n" + Tips.Pick();
        }
    }
}
