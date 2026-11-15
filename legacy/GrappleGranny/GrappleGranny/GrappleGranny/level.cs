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
namespace GrappleGranny
{
    public class level
    {
        public Vector2 startPosition;

        public int numGrapple;
        public int numGlide;
        public int numParachutes;

        public int numberoftries = 1;
        public float completiontime = 0.0f;

        public Color[,] levelmask;

        public level(Vector2 startposition, int numgrapple, int numglide, int numparachutes, ref Texture2D leveltexture)
        {
            startPosition = startposition;
            numGrapple = numgrapple;
            numParachutes = numparachutes;

            //Strip the textures into colour
            levelmask = new Color[800, 480];
            Color[] mask1d = new Color[800 * 480];
            leveltexture.GetData<Color>(mask1d);
            for (int j = 0; j < 480; j++)
            {
                for (int i = 0; i < 800; i++)
                {
                    levelmask[i, j] = mask1d[(j * 800) + i];
                }
            }
        }
    }
}
