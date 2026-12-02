using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace NPCPortraits.UI
{
    public class PortraitUI : UIState
    {
        // Hide the current portrait if the player's talkNPC isn't equal to this value
        private int TalkNPC = -1;

        private static Texture2D PortraitHolderImage = ModContent.Request<Texture2D>("NPCPortraits/Resources/PortraitImageHolder", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        private static Texture2D DisplayImage;


        // all besides npcName only serve as drawing guidelines
        private UIElement portraitHolderRef;
        private UIElement imageRef;
        private UIText npcName;

        private double hopTimer = 0;

        public bool HasImage => DisplayImage != null;

        public PortraitUI(int npc, string key)
        {
            TalkNPC = npc;

            // If the locale string is not recognized, this will throw an exception - i.e., a portrait will not be drawn
            DisplayImage = NPCPortraits.TryGetImage(key);
        }
        
        readonly Vector2 PortraitHolder_Offset = new Vector2(-370, 100);
        readonly Vector2 DisplayImage_Offset = new Vector2(-414, 56);
        public override void Update(GameTime gameTime)
        {
            // Bob up, down, then up again
            bool hopOver = hopTimer > 3 * Math.PI;
            if (!hopOver)
                hopTimer += 1 / 7.5f;
            float paddingBottom = hopOver ? 0 : 12.5f * (float)(Math.Sin(hopTimer) * (1 / (hopTimer + 1)));

            portraitHolderRef.Top.Set(PortraitHolder_Offset.Y - paddingBottom, 0);
            imageRef.Top.Set(DisplayImage_Offset.Y - paddingBottom, 0);

            base.Update(gameTime);
        }
        public override void OnInitialize()
        {
            static UIElement CreateReference(Texture2D image, Vector2 offset)
            {
                UIElement output = new UIElement();

                output.Width.Set(image.Width, 0);
                output.Height.Set(image.Height, 0);
                output.Left.Set(offset.X, 0.5f);
                output.Top.Set(offset.Y, 0);

                return output;
            }

            // Two reasons why I'm not just drawing the image, holder, and text manually:
            // 1. UIText has a black outline by default - I would have to make a shader / mess with vanilla rendering systems to otherwise achieve that effect
            // 2. I can position the UIText to always be at the bottom center of the portrait holder
            npcName = new UIText(Main.npc[TalkNPC].GivenName, 0.85f)
            {
                HAlign = 0.5f
            };
            npcName.Top.Set(0, 0.9f);

            // 'npcName' will be at 50% of this element's width,
            // 90% of this element's height (i.e. about halfway at the bottom edge of this element),
            // and at the same position as this panel
            portraitHolderRef = CreateReference(PortraitHolderImage, PortraitHolder_Offset);

            imageRef = CreateReference(DisplayImage, DisplayImage_Offset);

            // The HAlign and Top values should be be relative to the portrait holder's dimensions
            portraitHolderRef.Append(npcName);
            Append(portraitHolderRef);
            Append(imageRef);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Player player = Main.LocalPlayer;
            if (player.talkNPC == -1 || player.talkNPC != TalkNPC)
                ModContent.GetInstance<NPCPortraitsDisplay>().HidePortrait();

            static Rectangle RectFromRef(UIElement panel) =>
                new Rectangle(
                (int)panel.GetDimensions().X,
                (int)panel.GetDimensions().Y,
                (int)panel.GetDimensions().Width,
                (int)panel.GetDimensions().Height
                );

            spriteBatch.Draw(PortraitHolderImage, RectFromRef(portraitHolderRef), Color.White);
            spriteBatch.Draw(DisplayImage, RectFromRef(imageRef), Color.White);

            // draw the text as well
            base.DrawSelf(spriteBatch);
        }

    }
}
