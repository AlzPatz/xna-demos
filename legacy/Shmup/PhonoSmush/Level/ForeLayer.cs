using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace PhonoShmup
{
    public class ForeLayer
    {
        public Vector2 Trajectory = new Vector2(-0.3f, 0);
        protected Texture2D m_Texture;

        protected Collection<Tile> m_colUpperWall1;
        protected Collection<Tile> m_colUpperWall;
        protected Collection<Tile> m_colUpperBorder;
        protected Collection<Tile> m_colUpperPipes;
        protected Collection<Tile> m_colLowerWall;
        protected Collection<Tile> m_colLowerWall1;
        protected Collection<Tile> m_colLowerBorder;
        protected Collection<Tile> m_colLowerPipes;

        private Random rand = new Random();
        public const int TILESIZE = 256;
        public const int TILECOUNT = 8;
        public const int CANVAS_START = -580;
        public const int CANVAS_PLAYING = 600;
 
        protected enum TileType
        {
            Walls,
            Borders,
            Pipes
        }

        public ForeLayer()
        {
            int y ;
            int x = -(2 * TILESIZE);

            //Instanciate our collections
            
            m_colLowerBorder = new Collection<Tile>();
            m_colLowerPipes = new Collection<Tile>();
            m_colLowerWall = new Collection<Tile>();
            m_colLowerWall1 = new Collection<Tile>();
            m_colUpperBorder = new Collection<Tile>();
            m_colUpperPipes = new Collection<Tile>();
            m_colUpperWall = new Collection<Tile>();
            m_colUpperWall1 = new Collection<Tile>();


            for (int i = 0; i < TILECOUNT; i++)
            {
                y = CANVAS_START;
                m_colUpperWall1.Add(RandomTile(new Vector2(x, y), TileType.Walls, false));
                y += TILESIZE;
                m_colUpperWall.Add(RandomTile(new Vector2(x, y), TileType.Walls, false));
                y += TILESIZE;
                m_colUpperPipes.Add(RandomTile(new Vector2(x, y + TILESIZE /4), TileType.Pipes, false));
                m_colUpperBorder.Add(RandomTile(new Vector2(x, y), TileType.Borders, false));
                y += CANVAS_PLAYING;
                m_colLowerPipes.Add(RandomTile(new Vector2(x, y - TILESIZE /4), TileType.Pipes, true));
                m_colLowerBorder.Add(RandomTile(new Vector2(x, y), TileType.Borders, true));
                y += TILESIZE;
                m_colLowerWall.Add(RandomTile(new Vector2(x, y), TileType.Walls, true));
                y += TILESIZE;
                m_colLowerWall1.Add(RandomTile(new Vector2(x, y), TileType.Walls, true));

                x += TILESIZE;
            }
        }

        private Tile RandomTile(Vector2 position, TileType type, bool flip)
        {

            Tile newTile = new Tile();
            int x = 0;
            int y = 0;

            switch (type)
            {
                case TileType.Borders:
                    x = rand.Next(0, 4);
                    y = 0;
                    break;
                case TileType.Pipes:
                    x = rand.Next(0, 4);
                    y = 3;
                    break;
                case TileType.Walls:
                    x = rand.Next(0, 4);
                    y = rand.Next(1, 2);
                    break;
            }

            newTile.RectangleSource = new Rectangle(x * TILESIZE, y * TILESIZE, TILESIZE, TILESIZE);
            newTile.Position = position;
            newTile.Flip = flip;
            return newTile;
        }

        public void LoadContent(ContentManager content)
        {
            //Get the number of frames we have.
            m_Texture = content.Load<Texture2D>(@"graphics/TilesFront256");
        }

        public void Update(GameTime gameTime)
        {
            int x = -TILESIZE;
            int index = 0;

            bool bspawn = false;
            for (int i = 0; i < TILECOUNT; i++)
            {
                m_colUpperWall1[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colUpperWall[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colUpperPipes[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colUpperBorder[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colLowerPipes[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colLowerBorder[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colLowerWall[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                m_colLowerWall1[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);

                if (m_colUpperWall[i].Position.X < -(2*TILESIZE))
                {
                    index = i;
                    bspawn = true;
                }
                x += TILESIZE;
            }
            if (bspawn == true)
            {
                m_colUpperWall1.RemoveAt(index);
                m_colUpperWall.RemoveAt(index);
                m_colUpperBorder.RemoveAt(index);
                m_colUpperPipes.RemoveAt(index);
                m_colLowerPipes.RemoveAt(index);
                m_colLowerBorder.RemoveAt(index);
                m_colLowerWall.RemoveAt(index);
                m_colLowerWall1.RemoveAt(index);

                int y = CANVAS_START;
                m_colUpperWall1.Add(RandomTile(new Vector2(m_colUpperWall1[m_colUpperWall1.Count - 1].Position.X + TILESIZE, y), TileType.Walls, false));
                y += TILESIZE;
                m_colUpperWall.Add(RandomTile(new Vector2(m_colUpperWall[m_colUpperWall.Count - 1].Position.X + TILESIZE, y), TileType.Walls, false));
                y += TILESIZE;
                m_colUpperPipes.Add(RandomTile(new Vector2(m_colUpperPipes[m_colUpperPipes.Count - 1].Position.X + TILESIZE, y + TILESIZE /4), TileType.Pipes, false));
                m_colUpperBorder.Add(RandomTile(new Vector2(m_colUpperBorder[m_colUpperBorder.Count - 1].Position.X + TILESIZE, y), TileType.Borders, false));
                y += CANVAS_PLAYING;
                m_colLowerPipes.Add(RandomTile(new Vector2(m_colUpperPipes[m_colLowerPipes.Count - 1].Position.X + TILESIZE, y - TILESIZE /4), TileType.Pipes, false));
                m_colLowerBorder.Add(RandomTile(new Vector2(m_colLowerBorder[m_colLowerBorder.Count - 1].Position.X + TILESIZE, y), TileType.Borders, false));
                y += TILESIZE;
                m_colLowerWall.Add(RandomTile(new Vector2(m_colLowerWall[m_colLowerWall.Count - 1].Position.X + TILESIZE, y), TileType.Walls, false));
                y += TILESIZE;
                m_colLowerWall1.Add(RandomTile(new Vector2(m_colLowerWall1[m_colLowerWall1.Count - 1].Position.X + TILESIZE, y), TileType.Walls, false));
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (Tile tile in m_colUpperWall1)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.FlipVertically, 1.0f);
            }
            foreach (Tile tile in m_colUpperWall)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.FlipVertically, 1.0f);
            }
            foreach (Tile tile in m_colLowerWall)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
            }
            foreach (Tile tile in m_colUpperPipes)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.FlipVertically, 1.0f);
            }
            foreach (Tile tile in m_colLowerPipes)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
            }
            foreach (Tile tile in m_colUpperBorder)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.FlipVertically, 1.0f);
            }
            foreach (Tile tile in m_colLowerBorder)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
            }
            foreach (Tile tile in m_colLowerWall1)
            {
                spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
            }
        }
    }
}
