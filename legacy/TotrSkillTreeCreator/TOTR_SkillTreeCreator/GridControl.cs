using System.Diagnostics;
using System.Windows.Forms;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TOTR_SkillTreeCreator.XNA;

namespace TOTR_SkillTreeCreator
{
    class GridControl : GraphicsControl
    {
        public SkillIcon[,] skillIcons = new SkillIcon[4,7];

        Vector2 v2_grid_dimensions;
        Vector2 v2_grid_delta;

        Vector2 v2_border = new Vector2(3.0f, 3.0f);

        BasicEffect effect;
        Texture2D textureButton;
        SpriteFont font;

        VertexPositionColor[] vertices_lines = new VertexPositionColor[26];
        VertexPositionColor[] vertices_active_square_world = new VertexPositionColor[5]; //Line List
        VertexPositionColor[] vertices_active_square_local = new VertexPositionColor[5]; //Line Strip

        Color col_line_colour = Color.Gray;
        Color col_active_line_colour = Color.Red;

        //Click Event
        public event GridClick event_Click;

        protected override void Initialize()
        {
            base.Initialize();

            //Set up fixed XNA shader
            effect = new BasicEffect(GraphicsDevice);
            effect.Projection = Matrix.CreateOrthographicOffCenter(0,this.Width, this.Height, 0, 1, -1);
            effect.View = Matrix.Identity;
            effect.VertexColorEnabled = true;

            RasterizerState rast = new RasterizerState();
            rast.CullMode = CullMode.None;
            GraphicsDevice.RasterizerState = rast;

            font = content.Load<SpriteFont>("aFont");
            textureButton = content.Load<Texture2D>("skill_button");

            SetUpGridAndIcons();
        }

        void SetUpGridAndIcons()
        {
            for (int j = 0; j < 7; j++)
            {
                for (int i = 0; i < 4; i++)
                {
                    skillIcons[i, j] = new SkillIcon();
                }
            }

            v2_grid_dimensions = new Vector2(this.Size.Width, this.Size.Height);
            v2_grid_delta = new Vector2(v2_grid_dimensions.X / 4.0f, v2_grid_dimensions.Y / 7.0f);

            int i_line = 0;
            //Vertical Lines
            for (int i = 0; i < 5; i++)
            {
                if (i == 0)
                {
                    vertices_lines[i_line].Position = new Vector3(0, 0, 0);
                    vertices_lines[i_line+1].Position = new Vector3(0, this.Height - 1, 0);
                }
                else if (i == 4)
                {
                    vertices_lines[i_line].Position = new Vector3(this.Width -1, 0, 0);
                    vertices_lines[i_line + 1].Position = new Vector3(this.Width - 1, this.Height - 1, 0);
                }
                else
                {
                    vertices_lines[i_line].Position = new Vector3(1.0f * i * v2_grid_delta.X, 0, 0);
                    vertices_lines[i_line + 1].Position = new Vector3(1.0f * i * v2_grid_delta.X, this.Height - 1, 0);
                }

                i_line+=2;
            }
            //Horizontal Lines
            for (int i = 0; i < 8; i++)
            {
                if (i == 0)
                {
                    vertices_lines[i_line].Position = new Vector3(0, 0, 0);
                    vertices_lines[i_line + 1].Position = new Vector3(this.Width - 1, 0, 0);
                }
                else if (i == 7)
                {
                    vertices_lines[i_line].Position = new Vector3(0, this.Height - 1, 0);
                    vertices_lines[i_line + 1].Position = new Vector3(this.Width - 1, this.Height - 1, 0);
                }
                else
                {
                    vertices_lines[i_line].Position = new Vector3(0, 1.0f * i * v2_grid_delta.Y, 0);
                    vertices_lines[i_line + 1].Position = new Vector3(this.Width - 1, 1.0f * i * v2_grid_delta.Y, 0);
                }

                i_line+=2;
            }

            for (int i = 0; i < 26; i++) vertices_lines[i].Color = col_line_colour;

            vertices_active_square_local[0].Position = new Vector3(0, 0, 0);
            vertices_active_square_local[1].Position = new Vector3((int)v2_grid_delta.X, 0, 0);
            vertices_active_square_local[2].Position = new Vector3((int)v2_grid_delta.X, (int)v2_grid_delta.Y, 0);
            vertices_active_square_local[3].Position = new Vector3(0, (int)v2_grid_delta.Y, 0);
            vertices_active_square_local[4].Position = new Vector3(0, 0, 0);

            for (int i = 0; i < 5; i++)
            {
                vertices_active_square_world[i].Color = col_active_line_colour;
                vertices_active_square_local[i].Color = col_active_line_colour;
            }

        }

        protected override void Draw()
        {
            GraphicsDevice.Clear(Color.Black);

            //Draw Sprite Batch Stuff
            spriteBatch.Begin();

            //Draw all the Icons
            for (int j = 0; j < 7; j++)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (skillIcons[i, j].b_Valid)
                    {
                        if (skillIcons[i, j].b_Edited)
                        {
                            spriteBatch.Draw(textureButton, new Rectangle((int)((1.0f * i * v2_grid_delta.X) + v2_border.X), (int)((1.0f * j * v2_grid_delta.Y) + v2_border.Y),
                                                                                 (int)(v2_grid_delta.X - v2_border.X), (int)(v2_grid_delta.Y - v2_border.Y)), Color.Green);
                        }
                        else
                        {
                            spriteBatch.Draw(textureButton, new Rectangle((int)((1.0f * i * v2_grid_delta.X) + v2_border.X), (int)((1.0f * j * v2_grid_delta.Y) + v2_border.Y),
                                                     (int)(v2_grid_delta.X - v2_border.X), (int)(v2_grid_delta.Y - v2_border.Y)), Color.Red);
                        }
                    }
                }
            }

            spriteBatch.End();

            //Draw Rendered Content (Lines)
            effect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives<VertexPositionColor>(PrimitiveType.LineList, vertices_lines, 0, 13);

            for (int j = 0; j < 7; j++)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (skillIcons[i, j].b_Active)
                    {
                        for (int v = 0; v < 5; v++)
                        {
                            vertices_active_square_world[v].Position = vertices_active_square_local[v].Position + new Vector3(i * v2_grid_delta.X, j * v2_grid_delta.Y, 0);
                        }
                        GraphicsDevice.DrawUserPrimitives<VertexPositionColor>(PrimitiveType.LineStrip, vertices_active_square_world, 0, 4);
                    }
                }
            }

            base.Draw();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // Test_GraphicsControl
            // 
            this.ResumeLayout(false);

        }

        void ProcessClick(MouseEventArgs e)
        {
            int x = (int)e.X;
            int y = (int)e.Y;

            int delta_width = (int)v2_grid_delta.X;
            int delta_height = (int)v2_grid_delta.Y;

            x = x / delta_width;
            y = y / delta_height;

            event_Click(new Vector2(e.X, e.Y), new System.Drawing.Point(x,y));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(this.Parent.Enabled) ProcessClick(e);
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
        }

        protected override void OnClick(System.EventArgs e)
        {
            //No Mouse Position Information in the Click
            base.OnClick(e);
        }
    }
}
