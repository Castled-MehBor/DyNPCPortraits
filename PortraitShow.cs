using Microsoft.Xna.Framework;
using NPCPortraits.UI;
using Terraria;
using Terraria.ModLoader;

namespace NPCPortraits
{
    class PortraitShow : ModSystem
    {
        public override void UpdateUI(GameTime gameTime)
        {
            Player player = Main.LocalPlayer;
            NPC npc = player.TalkNPC;

            // If TalkNPC is not null (i.e. chat window is open), and npcChatText has changed (can occur even while it's open, ex. if 'Help' is selected)
            if (npc != null && Main.npcChatText != NPCPortraits.oldChatText)
            {
                // Will be the NPC's vanilla ID number if not modded, or the ModNPC's internal mod name '(Mod).(ModNPC name)'
                string npcID = npc.ModNPC != null ? $"{npc.ModNPC.Mod.Name}.{npc.ModNPC.Name}" : $"{npc.type}";

                if (NPCPortraits.isHappinessReport)
                {
                    // The price modifier determines the NPC's happiness
                    double happiness = player.currentShoppingSettings.PriceAdjustment;

                    // Attempt to find a triplet such that the above value is within the specified bounds.
                    // If found, display the associated image
                    ModContent.GetInstance<NPCPortraitsDisplay>().ShowPortrait(npc, NPCPortraits.GetIdentifier_Happiness(happiness, npcID));
                }

                else
                {
                    // Attempt to match the given locale string; if not possible, use the NPC ID and attempt to display a given 'default' portrait
                    bool locale = true;
                    string getKey = NPCPortraits.MatchTextWithLocale(Main.npcChatText);
                    if (getKey == null)
                    {
                        getKey = npcID;
                        locale = false;
                    }

                    // if 'locale' is true, get the identifier associated with the locale.
                    // otherwise, get the default portrait image associated with the NPC ID
                    string useKey = NPCPortraits.GetIdentifier(locale, getKey);
                    ModContent.GetInstance<NPCPortraitsDisplay>().ShowPortrait(npc, useKey);
                }
            }

            // Keep track of the previous npc chat if still talking to an NPC; otherwise set to null so that ANY npc chat is considered new
            NPCPortraits.oldChatText = npc == null ? null : Main.npcChatText;

            NPCPortraits.ClearTemp();
            NPCPortraits.isHappinessReport = false;
        }
    }
}
