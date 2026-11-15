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
namespace GoodOleGolf
{
    public class level
    {
        public Vector2 startPosition;

        public int Width;
        public int Height;

        public int numberofshots = 0;

        public Color[,] levelmask;

        public level(Vector2 startposition, int width, int height, ref Texture2D leveltexture)
        {
            startPosition = startposition;

            Width = width;
            Height = height;

            //Strip the textures into colour
            levelmask = new Color[width, height];
            Color[] mask1d = new Color[width * height];
            leveltexture.GetData<Color>(mask1d);
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++)
                {
                    levelmask[i, j] = mask1d[(j * width) + i];
                }
            }
        }
    }
}
