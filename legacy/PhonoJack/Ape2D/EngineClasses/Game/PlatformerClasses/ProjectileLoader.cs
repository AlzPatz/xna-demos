//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.CoreEngine;
using Ape2D.Components.GameScreen.PlatformerComponents.LevelObjects;
using Ape2D.BeatGameScreens;

namespace Ape2D.EngineClasses.Game.PlatformerClasses
{
    public class ProjectileLoader
    {
        //TextureArray
        Texture2D[] texturearray;

        public enum ProjectileType //Not used, want to link the enums up some how, but need to be accessible from flamer platform..use 0 for now
        {
            flamer
        }

        public struct ProjectileProperties
        {
            
            public  float xspeed;
            public float yspeed;

            public int numberofframes;
            public int msbetweenframes;
            public int framewidth;
            public int frameheight;
            public int repeatsequencestartframe;
            public int lengthofrepeatsequence;
            public int numberofdyingframes;

            public int hitpointleft;
            public int hitpointright;
            public int hitpointtop;
            public int hitpointbottom;

            public int startxoffset;
            public int startyoffset;

            public ProjectileProperties(float xs, float ys, int numfr, int msbetween, int fw, int fh, 
                                                int repeatstart, int repeatlength, int numdyingfr, int hitl, int hitr, 
                                                int hitt, int hitb, int xoff, int yoff)
            {

                xspeed = xs; yspeed = ys;
                numberofframes = numfr; msbetweenframes = msbetween; framewidth = fw; frameheight = fh; repeatsequencestartframe = repeatstart; 
                lengthofrepeatsequence = repeatlength; numberofdyingframes = numdyingfr; 
                hitpointleft = hitl; hitpointright = hitr; hitpointtop = hitt; hitpointbottom = hitb;
                startxoffset = xoff;
                startyoffset = yoff;
            }

        }

        public ProjectileProperties[] projectileProperties;

        public void LoadProjectileTexturesAndReferenceList(Engine engine)
        {
            projectileProperties = new ProjectileProperties[1];
            projectileProperties[0] = new ProjectileProperties(0.08f, 0.0f, 11, 125, 55, 25, 4,3,4,0,22, -6, 3, 25, 20); 

            //For now jsut one projectile type...flamer
            texturearray = new Texture2D[1];
            texturearray[0] = engine.Content.Load<Texture2D>("Content/CharacterSprites/Flamer/Fireball_55x25");
        }

        public void AddProjectile(ref float wx, ref float wy, ref int direction, ref int type)
        {
            float xspeed = direction * projectileProperties[type].xspeed;
            int xoffset = direction * projectileProperties[type].startxoffset; 
            Projectile projectile = new Projectile(wx, wy, ref xspeed, ref projectileProperties[type].yspeed,
                                    ref type, ref projectileProperties[type].numberofframes, ref projectileProperties[type].msbetweenframes, ref projectileProperties[type].framewidth,
                                    ref projectileProperties[type].frameheight, ref projectileProperties[type].repeatsequencestartframe, ref projectileProperties[type].lengthofrepeatsequence,
                                    ref projectileProperties[type].numberofdyingframes, ref projectileProperties[type].hitpointleft, ref projectileProperties[type].hitpointright,
                                    ref projectileProperties[type].hitpointtop, ref projectileProperties[type].hitpointbottom, ref xoffset,
                                    ref projectileProperties[type].startyoffset);

            //Add this new projectile to the static list of the platformerscreen
            screenPlatformer.listProjectilesToAdd.Add(projectile);
        }

        //Public accessor
        public Texture2D[] Textures { get { return texturearray; } set { texturearray = value; } }
    }
}
