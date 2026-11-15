using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;


namespace BrowseMe
{
    public partial class Form1 : Form
    {
       
        private Stopwatch t = new Stopwatch();
        bool pass = false;

        public Form1()
        {
            InitializeComponent();
            t.Start();
            wb.Navigate("REMOVED");
        }

        private void button1_Click(object sender, EventArgs e)
        {
            
            Loop();
        }

        private void Loop()
        {
            pass = false;

            do
            {
                if (t.ElapsedMilliseconds > 1500)
                {
                    //Process.Start("REMOVED");
                    wb.Refresh(WebBrowserRefreshOption.Completely);
                    //wb.Refresh();
                    t.Reset();
                    t.Start();
                }


                Application.DoEvents();

            } while (!pass);

        }

        private void button2_Click(object sender, EventArgs e)
        {
            pass = true;
        }
    }
}
