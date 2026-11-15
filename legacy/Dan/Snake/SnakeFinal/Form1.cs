using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SnakeFinal
{
    public partial class Form1 : Form
    {
        public PictureBox[,] picBoxGrid = new PictureBox[20, 20];

        public ArrayList yLocAL = new ArrayList();
        public ArrayList xLocAL = new ArrayList();
        public ArrayList turnPoints = new ArrayList();
        
        public int[] yLoc;
        public int[] xLoc;
        public int[] yLocBuff;
        public int[] xLocBuff;
        public int[] moveDir;

        public int applesEaten;
        public int timeCtr;
   
        public int moveSpeed = 1;

        Random rnd = new Random();

        public Form1()
        {
            for (int ctr = 0; ctr < 20; ctr++)
            {
                for (int ctr2 = 0; ctr2 < 20; ctr2++)
                {
                    picBoxGrid[ctr, ctr2] = new PictureBox();
                    picBoxGrid[ctr, ctr2].Size = new Size(30, 30);
                    picBoxGrid[ctr, ctr2].Location = new Point(ctr * 30, ctr2 * 30);
                    picBoxGrid[ctr, ctr2].BackColor = Color.Transparent;
                    picBoxGrid[ctr, ctr2].Name = string.Format("picBoxL{0}P{1}", ctr, ctr2);
                    picBoxGrid[ctr, ctr2].SendToBack();
                    Controls.Add(picBoxGrid[ctr,ctr2]);
                }
            }

            yLocAL.Add(rnd.Next(1, 19));
            xLocAL.Add(rnd.Next(1, 19));
            picBoxGrid[(int)xLocAL[0], (int)yLocAL[0]].Image = SnakeFinal.Properties.Resources.snakeHead;
            applesEaten++;

            EatApple();
            EatApple();
            EatApple();

            yLocAL.Add((int)yLocAL[applesEaten - 1]);
            xLocAL.Add((int)xLocAL[applesEaten - 1] - 1);
            picBoxGrid[(int)xLocAL[applesEaten], (int)yLocAL[applesEaten]].Image = SnakeFinal.Properties.Resources.snakeTail;
            applesEaten++;


            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LocAL2Array();
            timeCtr = 0;
            timer1.Enabled = true;            
        }

        private void TimerTick(object sender, EventArgs e)
        {
            LocBufferLoad();
            for (int ctr = 0; ctr < applesEaten; ctr++)
            {
                MoveSnake(ctr, moveDir[ctr]);                
                TurnCheck();                
            }
            timeCtr++;
        }

        public void TurnCheck()
        {
            for (int ctr = 1; ctr < applesEaten; ctr++)
            {
                for (int ctr2 = 0; ctr2 < turnPoints.Count;ctr2++)
                {
                    if (xLoc[ctr] == (int)turnPoints[ctr2] && yLoc[ctr] == (int)turnPoints[ctr2 + 1])
                    {
                        MakeTurn(ctr, (int)turnPoints[ctr2 + 3]);
                        moveDir[ctr] = (int)turnPoints[ctr2 + 2];

                        if (ctr == applesEaten - 1)
                        {
                            turnPoints.RemoveRange(ctr2, 4);
                        }
                    }           
                    ctr2++;
                    ctr2++;
                    ctr2++;
                }
            }
        }

        public void MakeTurn(int ctr,int turnDir)
        {
            switch (moveDir[ctr])
            {
                case 0:
                    
                    break;
                case 1:
                   
                    break;
                case 2:
                    if (ctr == 1)
                    {
                        if (turnDir == 0)
                        {
                            picBoxGrid[xLoc[1], yLoc[1]].Image = SnakeFinal.Properties.Resources.snakeLeft;
                        }
                        else if (turnDir == 1)
                        {
                            picBoxGrid[xLoc[1], yLoc[1]].Image = SnakeFinal.Properties.Resources.snakeRight;
                        }

                    }
                    else if (ctr < applesEaten)
                    {
                        picBoxGrid[xLoc[ctr - 1], yLoc[ctr - 1]].Image = SnakeFinal.Properties.Resources.snakeMiddlePart1;

                        if (turnDir == 0)
                        {
                            picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = SnakeFinal.Properties.Resources.snakeLeft;
                            picBoxGrid[xLoc[ctr - 1], yLoc[ctr - 1]].Image.RotateFlip(RotateFlipType.Rotate90FlipXY);
                        }
                        else if (turnDir == 1)
                        {
                            picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = SnakeFinal.Properties.Resources.snakeRight;
                            picBoxGrid[xLoc[ctr - 1], yLoc[ctr - 1]].Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
                        }
                    }
                    if (ctr == applesEaten - 1 && turnDir == 0)
                    {
                        picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = SnakeFinal.Properties.Resources.snakeTail;
                        picBoxGrid[xLoc[ctr], yLoc[ctr]].Image.RotateFlip(RotateFlipType.Rotate90FlipXY);
                    }
                    else if (ctr == applesEaten - 1 && turnDir == 1)
                    {
                        picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = SnakeFinal.Properties.Resources.snakeTail;
                        picBoxGrid[xLoc[ctr], yLoc[ctr]].Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
                    }
                    break;
                case 3:
                   
                    break;
            }
                
        }





        public void LocAL2Array()
        {
            xLoc = new int[xLocAL.Count];
            yLoc = new int[yLocAL.Count];
            moveDir = new int[xLocAL.Count];

            for (int ctr = 0; ctr < xLocAL.Count; ctr++)
            {
                xLoc[ctr] = (int)xLocAL[ctr];
                yLoc[ctr] = (int)yLocAL[ctr];
                moveDir[ctr] = 2;
            }
        }

        public void LocBufferLoad()
        {
            xLocBuff = new int[xLocAL.Count];
            yLocBuff = new int[yLocAL.Count];
            for (int ctr = 0; ctr < xLocAL.Count; ctr++)
            {
                xLocBuff[ctr] = xLoc[ctr];
                yLocBuff[ctr] = yLoc[ctr];
            }
        }


        public void MoveSnake(int ctr, int moveDirs)
        {
            switch (moveDirs)//0=left,1=up,2=right,3=down
            {
                case 0:
                    if ((xLoc[ctr] - moveSpeed) < 0)
                    {
                        xLoc[ctr] = 20;
                        picBoxGrid[xLoc[ctr] - moveSpeed, yLoc[ctr]].Image = picBoxGrid[xLocBuff[ctr], yLoc[ctr]].Image;
                    }
                    else
                    {
                        picBoxGrid[xLoc[ctr] - moveSpeed, yLoc[ctr]].Image = picBoxGrid[xLoc[ctr], yLoc[ctr]].Image;
                    }

                    if (ctr != 0)
                    {
                        if (ctr == applesEaten - 1)
                        {
                            if (xLoc[ctr] == 20)
                            {
                                picBoxGrid[0, yLoc[ctr]].Image = null;
                            }
                            else if (xLoc[ctr] != 20)
                            {
                                picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = null;
                            }
                        }
                        xLoc[ctr] = xLocBuff[ctr - 1];
                    }
                    if (ctr == applesEaten - 1)
                    {
                        switch (moveDir[0])
                        {
                            case 0:
                                xLoc[0] -= moveSpeed;
                                break;
                            case 1:
                                yLoc[0] -= moveSpeed;
                                break;
                            case 2:
                                xLoc[0] += moveSpeed;
                                break;
                            case 3:
                                yLoc[0] += moveSpeed;
                                break;
                        }
                    }
                    break;

                case 1:
                    if ((yLoc[ctr] - moveSpeed) < 0)
                    {
                        yLoc[ctr] = 20;
                        picBoxGrid[xLoc[ctr], yLoc[ctr] - moveSpeed].Image = picBoxGrid[xLoc[ctr], yLocBuff[ctr]].Image;
                    }
                    else
                    {
                        picBoxGrid[xLoc[ctr], yLoc[ctr] - moveSpeed].Image = picBoxGrid[xLoc[ctr], yLoc[ctr]].Image;
                    }

                    if (ctr != 0)
                    {
                        if (ctr == applesEaten - 1)
                        {
                            if (yLoc[ctr] == 20)
                            {
                                picBoxGrid[xLoc[ctr], 0].Image = null;
                            }
                            else if (yLoc[ctr] != 20)
                            {
                                picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = null;
                            }
                        }
                        yLoc[ctr] = yLocBuff[ctr - 1];
                    }
                    if (ctr == applesEaten - 1)
                    {
                        switch (moveDir[0])
                        {
                            case 0:
                                xLoc[0] -= moveSpeed;
                                break;
                            case 1:
                                yLoc[0] -= moveSpeed;
                                break;
                            case 2:
                                xLoc[0] += moveSpeed;
                                break;
                            case 3:
                                yLoc[0] += moveSpeed;
                                break;
                        }
                    }
                    break;

                case 2:
                    if ((xLoc[ctr] + moveSpeed) > 19)
                    {
                        xLoc[ctr] = -1;
                        picBoxGrid[xLoc[ctr] + moveSpeed, yLoc[ctr]].Image = picBoxGrid[xLocBuff[ctr], yLoc[ctr]].Image;
                    }
                    else
                    {
                        picBoxGrid[xLoc[ctr] + moveSpeed, yLoc[ctr]].Image = picBoxGrid[xLoc[ctr], yLoc[ctr]].Image;
                    }

                    if (ctr != 0)
                    {
                        if (ctr == applesEaten - 1)
                        {
                            if (xLoc[ctr] == -1)
                            {
                                picBoxGrid[19, yLoc[ctr]].Image = null;
                            }
                            else if (xLoc[ctr] != -1)
                            {
                                picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = null;
                            }
                        }
                        xLoc[ctr] = xLocBuff[ctr - 1];
                    }
                    if (ctr == applesEaten - 1)
                    {
                        switch (moveDir[0])
                        {
                            case 0:
                                xLoc[0] -= moveSpeed;
                                break;
                            case 1:
                                yLoc[0] -= moveSpeed;
                                break;
                            case 2:
                                xLoc[0] += moveSpeed;
                                break;
                            case 3:
                                yLoc[0] += moveSpeed;
                                break;
                        }
                    }
                    break;

                case 3:
                    if ((yLoc[ctr] + moveSpeed) > 19)
                    {
                        yLoc[ctr] = -1;
                        picBoxGrid[xLoc[ctr], yLoc[ctr] + moveSpeed].Image = picBoxGrid[xLoc[ctr], yLocBuff[ctr]].Image;
                    }
                    else
                    {
                        picBoxGrid[xLoc[ctr], yLoc[ctr] + moveSpeed].Image = picBoxGrid[xLoc[ctr], yLoc[ctr]].Image;
                    }

                    if (ctr != 0)
                    {
                        if (ctr == applesEaten - 1)
                        {
                            if (yLoc[ctr] == -1)
                            {
                                picBoxGrid[xLoc[ctr], 19].Image = null;
                            }
                            else if (yLoc[ctr] != -1)
                            {
                                picBoxGrid[xLoc[ctr], yLoc[ctr]].Image = null;
                            }
                        }
                        yLoc[ctr] = yLocBuff[ctr - 1];

                    }
                    if (ctr == applesEaten - 1)
                    {
                        switch (moveDir[0])
                        {
                            case 0:
                                xLoc[0] -= moveSpeed;
                                break;
                            case 1:
                                yLoc[0] -= moveSpeed;
                                break;
                            case 2:
                                xLoc[0] += moveSpeed;
                                break;
                            case 3:
                                yLoc[0] += moveSpeed;
                                break;
                        }
                    }
                    break;
            }
        }

        public void EatApple()
        {
            yLocAL.Add((int)yLocAL[applesEaten - 1]);
            xLocAL.Add((int)xLocAL[applesEaten - 1] - 1);
            if (applesEaten == 1)
            {
                picBoxGrid[(int)xLocAL[applesEaten], (int)yLocAL[applesEaten]].Image = SnakeFinal.Properties.Resources.snakeMiddlePart1;
            }
            else
            {
                picBoxGrid[(int)xLocAL[applesEaten], (int)yLocAL[applesEaten]].Image = SnakeFinal.Properties.Resources.snakeMiddlePart2;
            }
            applesEaten++;
        }

        private void SnakeKeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 'a')
            {
                switch (moveDir[0])
                {
                    case 0:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate90FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(3);
                        moveDir[0] = 3;
                        break;
                    case 1:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate90FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(0);
                        moveDir[0] = 0;
                        break;
                    case 2:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate90FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(1);
                        moveDir[0] = 1;
                        break;
                    case 3:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate90FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(2);
                        moveDir[0] = 2;
                        break;
                }
                turnPoints.Add(0);
            }
            if (e.KeyChar == 'd')
            {
                switch (moveDir[0])
                {
                    case 0:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate270FlipXY);                                                
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(1);
                        moveDir[0] = 1;
                        break;
                    case 1:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate270FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(2);
                        moveDir[0] = 2;
                        break;
                    case 2:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate270FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(3);
                        moveDir[0] = 3;
                        break;
                    case 3:
                        picBoxGrid[xLoc[0], yLoc[0]].Image.RotateFlip(RotateFlipType.Rotate270FlipXY);
                        turnPoints.Add(xLoc[0]);
                        turnPoints.Add(yLoc[0]);
                        turnPoints.Add(0);
                        moveDir[0] = 0;
                        break;
                }
                turnPoints.Add(1);
            }
             
        }





        
    }
}
