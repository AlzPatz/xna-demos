using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Microsoft.Xna.Framework.Media;

namespace DansCardGames
{
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;
        DeckOfCards deckOfCards = new DeckOfCards();
        Texture2D CardBack;
        TouchCollection lastTouches;
        TouchCollection currentTouches;
        int textureX = 72;
        int textureY = 96;
        int touchedCard;
        List<Card> drawOrder = new List<Card>();

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            // Frame rate is 30 fps by default for Windows Phone.
            TargetElapsedTime = TimeSpan.FromTicks(333333);
        }

        protected override void Initialize()
        {

            base.Initialize();
        }

        protected override void LoadContent()
        {
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);            

            for (int i = 0; i < 53; i++)
            {
                if (i != 52)
                {
                    deckOfCards.Deck[i].texture = Content.Load<Texture2D>((i + 1).ToString());
                }
                else
                    CardBack = Content.Load<Texture2D>((i + 1).ToString());
            }

            int cards2Draw = -1;
            for (int i = 0; i < 52; i++)
            {
                if (deckOfCards.Deck[i].Visable)
                    cards2Draw++;

            }
            SetDrawOrder(cards2Draw);
        }

        protected override void UnloadContent()
        {

        }

        private Vector2 CheckBounds(Vector2 v2)
        {
            v2.X -= textureX / 2;
            if (v2.X < 0)
                v2.X = 0;
            if (v2.X + textureX > graphics.PreferredBackBufferWidth)
                v2.X = graphics.PreferredBackBufferWidth - textureX;
            v2.Y -= textureY / 2;
            if (v2.Y < 0)
                v2.Y = 0;
            if (v2.Y + textureY > graphics.PreferredBackBufferHeight)
                v2.Y = graphics.PreferredBackBufferHeight - textureY;
            return v2;
        }

        private void SetDrawOrder(int highestIndex)
        {
            for (int i = 0; i < 52; i++)
            {
                if (deckOfCards.Deck[i].Visable && i != highestIndex)
                {
                    deckOfCards.Deck[i].ZIndex = i;
                    drawOrder.Add(deckOfCards.Deck[i]);
                }
                else if (deckOfCards.Deck[i].Visable && i == highestIndex)
                {
                    deckOfCards.Deck[highestIndex].ZIndex = drawOrder.Count - 1;
                    drawOrder.Add(deckOfCards.Deck[highestIndex]);
                }
            }
        }

        public void GetTouchedCard(Vector2 v2)
        {
            int higestIndex = -1;
            for (int i = 0; i < 52; i++)
            {                
                if (deckOfCards.Deck[i].Visable)
                {
                    if (v2.X > deckOfCards.Deck[i].position.X && v2.X < deckOfCards.Deck[i].position.X + textureX
                        && v2.Y > deckOfCards.Deck[i].position.Y && v2.Y < deckOfCards.Deck[i].position.Y + textureY)
                    {
                        if (deckOfCards.Deck[i].ZIndex > higestIndex)                        
                            higestIndex = i;                        
                    }
                    else
                        touchedCard = -1;                    
                }                
            }
            touchedCard = higestIndex;
            if (higestIndex != -1)
                SetDrawOrder(higestIndex);            
        }

        protected override void Update(GameTime gameTime)
        {
            // Allows the game to exit
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
                this.Exit();

            lastTouches = currentTouches;
            currentTouches = TouchPanel.GetState();
            foreach (TouchLocation location in currentTouches)
            {
                switch (location.State)
                {
                    case TouchLocationState.Pressed:
                        GetTouchedCard(location.Position);                                                
                        break;
                    case TouchLocationState.Released:
                        break;
                    case TouchLocationState.Moved:
                        if (touchedCard != -1)
                            deckOfCards.Deck[touchedCard].position = CheckBounds(location.Position);
                        break;
                }
            }
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);

            spriteBatch.Begin();

            for (int i = 0; i < drawOrder.Count; i++)
            {
                spriteBatch.Draw(drawOrder[i].texture, drawOrder[i].position, Color.White);
            }
            spriteBatch.End();


            base.Draw(gameTime);
        }
    }
}
