using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PhonoShmup
{
    public class Tile
    {
        public Rectangle RectangleSource;
        public bool Flip { get; set; }
        public Vector2 Position;
    }
}
