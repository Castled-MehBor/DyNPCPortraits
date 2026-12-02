using Microsoft.Xna.Framework;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace NPCPortraits.UI
{
    [Autoload(Side = ModSide.Client)]
    public class NPCPortraitsDisplay : ModSystem
    {
        // There will only be 1 portrait visible at a time for the player using this mod
        private UserInterface portrait;

        bool PortraitActive => portrait?.CurrentState != null;

        public override void UpdateUI(GameTime gameTime)
        {
            // For the portrait bounce
            portrait?.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int npcDialogIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: NPC / Sign Dialog"));
            if (npcDialogIndex != -1)
            {
                layers.Insert(npcDialogIndex, new LegacyGameInterfaceLayer(
                    "NPCPortraits: Dynamic Portrait Image",
                    delegate
                    {
                        if (PortraitActive)
                            portrait.Draw(Main.spriteBatch, new GameTime());

                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        public void ShowPortrait(int npc, string locale)
        {
            // Display a new portrait if the locale string has a corresponding portrait image
            PortraitUI ui = new(npc, locale);

            // If there is no portrait image for the locale string, hide the current one, or do nothing is there currently isn't one
            if(!ui.HasImage)
            {
                HidePortrait();
                return;
            }

            portrait = new UserInterface();
            ui.Activate();
            portrait.SetState(ui);
        }

        public void HidePortrait()
        {
            portrait?.SetState(null);
            portrait = null;
        }
    }
}
