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
    public class BackLayer
    {
        public Vector2 Trajectory = new Vector2(-0.4f,0);
        protected Texture2D m_Texture;
        protected Collection<Tile>[] m_tiles;

        private Random rand = new Random();
        public const int TILESIZE = 128;
        public const int TILECOUNT = 20;

        public BackLayer()
        {
            int y = -(4 * TILESIZE);

            m_tiles = new Collection<Tile>[TILECOUNT];
            for(int i = 0; i < m_tiles.Length; i ++)
            {
                int x = -TILESIZE;
                y += TILESIZE;
                    
                m_tiles[i] = new Collection<Tile>();

                //Fill our starting level background layer
                for (int j = 0; j < TILECOUNT; j++)
                {
                    x += TILESIZE;
                    m_tiles[i].Add(RandomTile(new Vector2(x, y)));
                }
            }
        }

        private Tile RandomTile(Vector2 position)
        {
            
            Tile newTile = new Tile();
            int x = rand.Next(0, 3);
            int y = rand.Next(0, 1);

            newTile.RectangleSource = new Rectangle(x * TILESIZE ,y * TILESIZE,TILESIZE,TILESIZE);
            newTile.Position = position;
            newTile.Flip = Convert.ToBoolean(rand.Next(0, 2));

            return newTile;
        }

        public void LoadContent(ContentManager content)
        {
            //Get the number of frames we have.
            m_Texture = content.Load<Texture2D>(@"graphics/TilesBack128");
        }

        public void Update(GameTime gameTime)
        {
            int y = 0;
            int index = 0;
            foreach(Collection<Tile>col in m_tiles)
            {
                bool bspawn = false;
                for( int i  =  0; i < col.Count; i ++)
                {
                    //Update position of each tile
                    col[i].Position += (Trajectory * (float)gameTime.ElapsedGameTime.TotalMilliseconds);
                    if(col[i].Position.X < -(4*TILESIZE))
                    {
                        index = i;
                        bspawn = true;
                    }
                }
                if(bspawn == true)
                {
                    col.RemoveAt(index);
                    col.Add(RandomTile(new Vector2(col[col.Count-1].Position.X + TILESIZE,y)));
                }
                y+= TILESIZE;
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (Collection<Tile> col in m_tiles)
            {
                foreach (Tile tile in col)
                {
                    SpriteEffects effect = SpriteEffects.None;
                    if (tile.Flip == true)
                    {
                        effect = SpriteEffects.FlipHorizontally ;
                    }
                    spriteBatch.Draw(m_Texture, tile.Position, tile.RectangleSource, Color.White, 0.0f, Vector2.Zero, 1.0f, effect, 1.0f);
                }
            }            
        }
    }
}
