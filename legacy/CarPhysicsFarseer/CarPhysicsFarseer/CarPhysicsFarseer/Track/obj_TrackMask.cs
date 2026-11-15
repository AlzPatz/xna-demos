using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;

namespace CarPhysicsFarseer
{
    public class obj_TrackMask
    {
        public short[,] Mask;
        public int Width;
        public int Height;

        public obj_TrackMask(Texture2D texture)
        {
            Color[] pixels_1d = new Color[texture.Width * texture.Height];
            texture.GetData<Color>(pixels_1d);
            Color[,] pixels_2d = new Color[texture.Width , texture.Height];
            for (int j = 0; j < texture.Height; j++)
            {
                for (int i = 0; i < texture.Width; i++)
                {
                    pixels_2d[i, j] = pixels_1d[(j * texture.Width) + i];
                }
            }

            Mask = new short[texture.Width, texture.Height];
            Width = texture.Width;
            Height = texture.Height;

            for (int j = 0; j < Height; j++)
            {
                for (int i = 0; i < Width; i++)
                {
                    if (pixels_2d[i, j] == new Color(0, 0, 0))
                    {
                        //System.Diagnostics.Debug.WriteLine("Found Black");
                        Mask[i, j] = 1;
                    }
                    else if (pixels_2d[i, j] == new Color(50, 100, 0))
                    {
                        //System.Diagnostics.Debug.WriteLine("Found Grass");
                        Mask[i, j] = 2;
                    }
                    else if (pixels_2d[i, j] == new Color(255, 255, 0))
                    {
                        //System.Diagnostics.Debug.WriteLine("Found Gravel");
                        Mask[i, j] = 3;
                    }
                    else
                    {
                        //System.Diagnostics.Debug.WriteLine("Found Northing");
                        Mask[i, j] = 0;
                    }
                }
            }
        }


    }
}
