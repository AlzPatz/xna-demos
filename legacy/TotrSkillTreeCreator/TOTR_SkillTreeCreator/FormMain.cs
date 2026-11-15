using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TOTR_SkillTreeCreator.SkillTree;
using TOTR_SkillTreeCreator.XNA;
using TOTR_SkillTreeCreator.XML;
using TOTR_SkillTreeCreator.TextImport;

namespace TOTR_SkillTreeCreator
{
    //Delegates
    public delegate void GridClick(Vector2 v2_position, System.Drawing.Point grid_location);

    public delegate void UpdateCall();

    //State
    public enum ProgramState { Normal, ImportingFromTextFile }

    public partial class FormMain : Form
    {
        //Control
        public bool b_controls_enabled = false;
        System.Drawing.Point pointActive;
        int i_tabActive;
        public ProgramState State = ProgramState.Normal;

        //XNA Grid Control
        GridControl[] grid;

        //Skill Tree Data Object
        SkillTreeData Tree;

        //TextFile Entry Data
        List<TextFileEntry> txt_entries = new List<TextFileEntry>();

        //Update Event
        public event UpdateCall event_TreeDataChange;

        public FormMain()
        {
            InitializeComponent();
            InitializeGrids();

            //Hook up Delegates
            event_TreeDataChange += new UpdateCall(UpdateGUI_TreeData);
            event_TreeDataChange += new UpdateCall(UpdateGUI_SelectedSkillData);
            event_TreeDataChange += new UpdateCall(UpdateGUI_SkillTree);
        }

        void InitializeGrids()
        {
            grid = new GridControl[3];
            for (int i = 0; i < 3; i++)
            {
                grid[i] = new GridControl();
                grid[i].Location = new System.Drawing.Point(0, 0);
                grid[i].Size = new Size(this.TabsSkillTree.Width - 10, this.TabsSkillTree.Height - 27);
            }

            this.tabPageOne.Controls.Add(grid[0]);
            this.tabPageTwo.Controls.Add(grid[1]);
            this.tabPageThree.Controls.Add(grid[2]);

            //Hook up functions to event
            grid[0].event_Click += new GridClick(Grid_Click_One);
            grid[1].event_Click += new GridClick(Grid_Click_Two);
            grid[2].event_Click += new GridClick(Grid_Click_Three);

        }

        void ResetInput()
        {
            i_tabActive = 0;
            pointActive = new System.Drawing.Point(0, 0);
            SetActivePoint(i_tabActive, pointActive);
        }

        void SetActivePoint(int i_tab_active, System.Drawing.Point point_active)
        {
            pointActive = point_active;
            i_tabActive = i_tab_active;

            //XNA piece
            //Set all active to null
            for (int g = 0; g < 3; g++)
            {
                if (grid[g].skillIcons[0, 0] != null)
                {
                    for (int y = 0; y < 7; y++)
                    {
                        for (int x = 0; x < 4; x++)
                        {
                            grid[g].skillIcons[x, y].b_Active = false;
                        }
                    }
                }
            }
            if (grid[i_tab_active].skillIcons[point_active.X, point_active.Y] != null)
            {
                //Make Current one active
                grid[i_tab_active].skillIcons[point_active.X, point_active.Y].b_Active = true;
            }

            UpdateGUI_SelectedSkillData();
        }
        void Process_Grid_Click(int i_grid, Vector2 v2_position, System.Drawing.Point point)
        {
            SetActivePoint(i_grid, point);

            switch (State)
            {
                case ProgramState.Normal:
                    break;
                case ProgramState.ImportingFromTextFile:
                    ProcessNextItemFromTextFile();
                    break;
            }
            
            //System.Diagnostics.Debug.WriteLine("Clicked on tab : " + i_grid.ToString() + " | at : "+v2_position.ToString() + " | which is grid location : + "+ point.ToString());
        }

        #region tab click delegates
        void Grid_Click_One(Vector2 v2_position, System.Drawing.Point grid_location) { Process_Grid_Click(0, v2_position, grid_location); }
        void Grid_Click_Two(Vector2 v2_position, System.Drawing.Point grid_location) { Process_Grid_Click(1, v2_position, grid_location); }
        void Grid_Click_Three(Vector2 v2_position, System.Drawing.Point grid_location) { Process_Grid_Click(2, v2_position, grid_location); }
        #endregion

        private void txtPageNameOne_TextChanged(object sender, EventArgs e)
        {
            if (tabPageOne.Text != "null")
            {
                tabPageOne.Text = txtPageNameOne.Text;
                Tree.SkillTreePageName0 = tabPageOne.Text;
            }
        }

        private void txtPageNameTwo_TextChanged(object sender, EventArgs e)
        {
            if (tabPageTwo.Text != "null")
            {
                tabPageTwo.Text = txtPageNameTwo.Text;
                Tree.SkillTreePageName1 = tabPageTwo.Text;
            }
        }

        private void txtPageNameThree_TextChanged(object sender, EventArgs e)
        {
            if (tabPageThree.Text != "null")
            {
                tabPageThree.Text = txtPageNameThree.Text;
                Tree.SkillTreePageName2 = tabPageThree.Text;
            }
        }

        void SwitchAllEnabledStates(bool b_state)
        {
            txtBorderCount.Enabled = b_state;
            txtCaption.Enabled = b_state;
            txtPageNameOne.Enabled = b_state;
            txtPageNameThree.Enabled = b_state;
            txtPageNameTwo.Enabled = b_state;
            txtSkillName.Enabled = b_state;
            txtSkillTreeTitle.Enabled = b_state;
            TabsSkillTree.Enabled = b_state;
            btnSave.Enabled = b_state;
            txtRequiredSkill.Enabled = b_state;
            comboMaxValue.Enabled = b_state;
            btnNullSkill.Enabled = b_state;
            btnImportText.Enabled = b_state;
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            if (!b_controls_enabled)
            {
                b_controls_enabled = true;
                SwitchAllEnabledStates(b_controls_enabled);
            }

            //Reset Selection
            ResetTree();
            ResetInput();
            WipeAllEditedInformation();
        }

        void ResetTree()
        {
            //Make new Tree Object
            Tree = new SkillTreeData();
            Tree.SkillTreePage0 = new List<SkillTreeRow>();
            Tree.SkillTreePage1 = new List<SkillTreeRow>();
            Tree.SkillTreePage2 = new List<SkillTreeRow>();

            Tree.SkillTreeTitle = "Skill Tree Title";

            for (int page = 0; page < 3; page++)
            {
                switch (page)
                {
                    case 0:
                        Tree.SkillTreePageName0 = "Page One";
                        break;
                    case 1:
                        Tree.SkillTreePageName1 = "Page Two";
                        break;
                    case 2:
                        Tree.SkillTreePageName2 = "Page Three";
                        break;
                }

                for (int row = 0; row < 7; row++)
                {
                    SkillTreeRow temp_row = new SkillTreeRow();
                    temp_row.RowNumber = row;
                    ReturnNullRow(temp_row);

                    switch (page)
                    {
                        case 0:
                            Tree.SkillTreePage0.Add(temp_row);
                            break;
                        case 1:
                            Tree.SkillTreePage1.Add(temp_row);
                            break;
                        case 2:
                            Tree.SkillTreePage2.Add(temp_row);
                            break;
                    }
                }
            }

            //Fire Update Event
            event_TreeDataChange();
            TabsSkillTree.SelectedIndex = 0;
        }

        void ReturnNullRow(SkillTreeRow row)
        {
            row.Caption0 = "null";
            row.Caption1 = "null";
            row.Caption2 = "null";
            row.Caption3 = "null";
            row.BorderCount0 = "null";
            row.BorderCount1 = "null";
            row.BorderCount2 = "null";
            row.BorderCount3 = "null";
            row.CurrentValue0 = 0;
            row.CurrentValue1 = 0;
            row.CurrentValue2 = 0;
            row.CurrentValue3 = 0;
            row.Image0 = "null";
            row.Image1 = "null";
            row.Image2 = "null";
            row.Image3 = "null";
            row.MaxValue0 = 0;
            row.MaxValue1 = 0;
            row.MaxValue2 = 0;
            row.MaxValue3 = 0;
            row.Name0 = "null";
            row.Name1 = "null";
            row.Name2 = "null";
            row.Name3 = "null";
            row.PrerequisiteSkill0 = "0";
            row.PrerequisiteSkill1 = "0";
            row.PrerequisiteSkill2 = "0";
            row.PrerequisiteSkill3 = "0";
        }

        private void btnTest_Click(object sender, EventArgs e)
        {
            SkillTreeRow test_row = new SkillTreeRow();
            test_row.RowNumber = 0;
            test_row.Caption0 = "Caption0";
            test_row.Caption1 = "Caption1";
            test_row.Caption2 = "Caption2";
            test_row.Caption3 = "Caption3";
            test_row.BorderCount0 = "border0";
            test_row.BorderCount1 = "border1";
            test_row.BorderCount2 = "border2";
            test_row.BorderCount3 = "border3";
            test_row.CurrentValue0 = 0;
            test_row.CurrentValue1 = 1;
            test_row.CurrentValue2 = 2;
            test_row.CurrentValue3 = 3;
            test_row.Image0 = "Image0";
            test_row.Image1 = "Image1";
            test_row.Image2 = "Image2";
            test_row.Image3 = "Image3";
            test_row.MaxValue0 = 0;
            test_row.MaxValue1 = 1;
            test_row.MaxValue2 = 2;
            test_row.MaxValue3 = 3;
            test_row.Name0 = "NameOne";
            test_row.Name1 = "NameTwo";
            test_row.Name2 = "NameTwo";
            test_row.Name3 = "NameThree";
            test_row.PrerequisiteSkill0 = "000";
            test_row.PrerequisiteSkill1 = "000";
            test_row.PrerequisiteSkill2 = "000";
            test_row.PrerequisiteSkill3 = "000";

            SkillTreeData tree = new SkillTreeData();
            tree.SkillTreeTitle = "Test Tree";
            tree.SkillTreePageName0 = "Page One";
            tree.SkillTreePageName1 = "Page Two";
            tree.SkillTreePageName2 = "Page Three";

            tree.SkillTreePage0 = new List<SkillTreeRow>();
            for (int i = 0; i < 7; i++)
            {
                tree.SkillTreePage0.Add(test_row);
            }
            tree.SkillTreePage1 = new List<SkillTreeRow>();
            for (int i = 0; i < 7; i++)
            {
                tree.SkillTreePage1.Add(test_row);
            }
            tree.SkillTreePage2 = new List<SkillTreeRow>();
            for (int i = 0; i < 7; i++)
            {
                tree.SkillTreePage2.Add(test_row);
            }

            XML_ReaderWriter.Write<SkillTreeData>(tree, "TestTree.xml");

            SkillTreeData load = XML_ReaderWriter.Read<SkillTreeData>("TestTree.xml");
        }

        public void UpdateGUI_TreeData()
        {
            txtSkillTreeTitle.Text = Tree.SkillTreeTitle;
            txtPageNameOne.Text = Tree.SkillTreePageName0;
            txtPageNameTwo.Text = Tree.SkillTreePageName1;
            txtPageNameThree.Text = Tree.SkillTreePageName2;
        }

        public void UpdateGUI_SelectedSkillData()
        {
            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[pointActive.Y];

            switch (pointActive.X)
            {
                case 0:
                    lblImageNumber.Text = temp_row.Image0;
                    txtSkillName.Text = temp_row.Name0;
                    txtBorderCount.Text = temp_row.BorderCount0;
                    txtRequiredSkill.Text = temp_row.PrerequisiteSkill0;
                    comboMaxValue.Text = temp_row.MaxValue0.ToString();
                    txtCaption.Text = temp_row.Caption0;
                    break;
                case 1:
                    lblImageNumber.Text = temp_row.Image1;
                    txtSkillName.Text = temp_row.Name1;
                    txtBorderCount.Text = temp_row.BorderCount1;
                    txtRequiredSkill.Text = temp_row.PrerequisiteSkill1;
                    comboMaxValue.Text = temp_row.MaxValue1.ToString();
                    txtCaption.Text = temp_row.Caption1;
                    break;
                case 2:
                    lblImageNumber.Text = temp_row.Image2;
                    txtSkillName.Text = temp_row.Name2;
                    txtBorderCount.Text = temp_row.BorderCount2;
                    txtRequiredSkill.Text = temp_row.PrerequisiteSkill2;
                    comboMaxValue.Text = temp_row.MaxValue2.ToString();
                    txtCaption.Text = temp_row.Caption2;
                    break;
                case 3:
                    lblImageNumber.Text = temp_row.Image3;
                    txtSkillName.Text = temp_row.Name3;
                    txtBorderCount.Text = temp_row.BorderCount3;
                    txtRequiredSkill.Text = temp_row.PrerequisiteSkill3;
                    comboMaxValue.Text = temp_row.MaxValue3.ToString();
                    txtCaption.Text = temp_row.Caption3;
                    break;
            }

            //comboRequiredPoints.SelectedItem = comboRequiredPoints.Items[0];
            //comboMaxValue.SelectedItem = comboMaxValue.Items[0];
        }

        public void UpdateGUI_SkillTree()
        {
            #region ReadFromSkillTree
            for (int g = 0; g < 3; g++)
            {
                if (grid[g].skillIcons[0, 0] != null)
                {
                    for (int x = 0; x < 4; x++)
                    {
                        for (int y = 0; y < 7; y++)
                        {
                            switch (g)
                            {
                                case 0:
                                    switch (x)
                                    {
                                        case 0:
                                            if (Tree.SkillTreePage0[y].Name0 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name0;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 1:
                                            if (Tree.SkillTreePage0[y].Name1 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name1;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 2:
                                            if (Tree.SkillTreePage0[y].Name2 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name2;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 3:
                                            if (Tree.SkillTreePage0[y].Name3 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name3;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                    }
                                    break;
                                case 1:
                                    switch (x)
                                    {
                                        case 0:
                                            if (Tree.SkillTreePage1[y].Name0 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name0;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 1:
                                            if (Tree.SkillTreePage1[y].Name1 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name1;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 2:
                                            if (Tree.SkillTreePage1[y].Name2 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name2;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 3:
                                            if (Tree.SkillTreePage1[y].Name3 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name3;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                    }
                                    break;
                                case 2:
                                    switch (x)
                                    {
                                        case 0:
                                            if (Tree.SkillTreePage2[y].Name0 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name0;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 1:
                                            if (Tree.SkillTreePage2[y].Name1 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name1;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 2:
                                            if (Tree.SkillTreePage2[y].Name2 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name2;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                        case 3:
                                            if (Tree.SkillTreePage2[y].Name3 != "null")
                                            {
                                                grid[g].skillIcons[x, y].b_Valid = true;
                                                grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name3;
                                            }
                                            else grid[g].skillIcons[x, y].b_Valid = false;
                                            break;
                                    }
                                    break;
                            }
                        }
                    }
                }
            }
            #endregion
        }

        private void TabsSkillTree_SelectedIndexChanged(object sender, EventArgs e)
        {
            int g = TabsSkillTree.SelectedIndex;

            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 7; y++)
                {
                    switch (g)
                    {
                        case 0:
                            switch (x)
                            {
                                case 0:
                                    if (Tree.SkillTreePage0[y].Name0 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name0;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 1:
                                    if (Tree.SkillTreePage0[y].Name1 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name1;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 2:
                                    if (Tree.SkillTreePage0[y].Name2 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name2;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 3:
                                    if (Tree.SkillTreePage0[y].Name3 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage0[y].Name3;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                            }
                            break;
                        case 1:
                            switch (x)
                            {
                                case 0:
                                    if (Tree.SkillTreePage1[y].Name0 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name0;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 1:
                                    if (Tree.SkillTreePage1[y].Name1 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name1;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 2:
                                    if (Tree.SkillTreePage1[y].Name2 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name2;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 3:
                                    if (Tree.SkillTreePage1[y].Name3 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage1[y].Name3;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                            }
                            break;
                        case 2:
                            switch (x)
                            {
                                case 0:
                                    if (Tree.SkillTreePage2[y].Name0 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name0;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 1:
                                    if (Tree.SkillTreePage2[y].Name1 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name1;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 2:
                                    if (Tree.SkillTreePage2[y].Name2 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name2;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                                case 3:
                                    if (Tree.SkillTreePage2[y].Name3 != "null")
                                    {
                                        grid[g].skillIcons[x, y].b_Valid = true;
                                        grid[g].skillIcons[x, y].s_Text = Tree.SkillTreePage2[y].Name3;
                                    }
                                    else grid[g].skillIcons[x, y].b_Valid = false;
                                    break;
                            }
                            break;
                    }
                }
            }
            SetActivePoint(g, new System.Drawing.Point(0, 0));
        }

        private void btnNullSkill_Click(object sender, EventArgs e)
        {
            NullSkillOnCurrentPage(pointActive);
            UpdateGUI_SkillTree();
        }

        void NullSkillOnCurrentPage(System.Drawing.Point point)
        {
            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[point.Y];

            switch (point.X)
            {
                case 0:
                    temp_row.Image0 = "null";
                    temp_row.Name0 = "null";
                    temp_row.BorderCount0 = "null";
                    temp_row.PrerequisiteSkill0 = "0";
                    temp_row.MaxValue0 = 0;
                    temp_row.Caption0 = "null";
                    break;
                case 1:
                    temp_row.Image1 = "null";
                    temp_row.Name1 = "null";
                    temp_row.BorderCount1 = "null";
                    temp_row.PrerequisiteSkill1 = "0";
                    temp_row.MaxValue1 = 0;
                    temp_row.Caption1 = "null";
                    break;
                case 2:
                    temp_row.Image2 = "null";
                    temp_row.Name2 = "null";
                    temp_row.BorderCount2 = "null";
                    temp_row.PrerequisiteSkill2 = "0";
                    temp_row.MaxValue2 = 0;
                    temp_row.Caption2 = "null";
                    break;
                case 3:
                    temp_row.Image3 = "null";
                    temp_row.Name3 = "null";
                    temp_row.BorderCount3 = "null";
                    temp_row.PrerequisiteSkill3 = "0";
                    temp_row.MaxValue3 = 0;
                    temp_row.Caption3 = "null";
                    break;
            }

            UpdateGUI_SelectedSkillData();
        }

        private void txtSkillTreeTitle_TextChanged(object sender, EventArgs e)
        {
            if (Tree.SkillTreeTitle != "null") Tree.SkillTreeTitle = txtSkillTreeTitle.Text;
        }

        private void txtSkillName_TextChanged(object sender, EventArgs e)
        {
            if (txtSkillName.Text != "null")
            {
                UpdateTreeSkillName(txtSkillName.Text);
                event_TreeDataChange();
            }
        }

        void UpdateTreeSkillName(string name)
        {
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited = true;
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Active = true;
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].s_Text = name;

            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[pointActive.Y];

            switch (pointActive.X)
            {
                case 0:
                    temp_row.Name0 = name;
                    break;
                case 1:
                    temp_row.Name1 = name;
                    break;
                case 2:
                    temp_row.Name2 = name;
                    break;
                case 3:
                    temp_row.Name3 = name;
                    break;
            }
        }

        private void txtBorderCount_TextChanged(object sender, EventArgs e)
        {
            if (txtBorderCount.Text != "null")
            {
                UpdateTreeSkillBorders(txtBorderCount.Text);
                event_TreeDataChange();
            }
        }

        void UpdateTreeSkillBorders(string text)
        {
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited = true;
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Active = true;

            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[pointActive.Y];

            switch (pointActive.X)
            {
                case 0:
                    temp_row.BorderCount0 = text;
                    break;
                case 1:
                    temp_row.BorderCount1 = text;
                    break;
                case 2:
                    temp_row.BorderCount2 = text;
                    break;
                case 3:
                    temp_row.BorderCount3 = text;
                    break;
            }
        }

        private void txtRequiredSkill_TextChanged(object sender, EventArgs e)
        {
            if (txtRequiredSkill.Text != "null")
            {
                UpdateTreeSkillRequiredSkill(txtRequiredSkill.Text);
                event_TreeDataChange();
            }
        }

        void UpdateTreeSkillRequiredSkill(string text)
        {
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited = true;
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Active = true;

            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[pointActive.Y];

            switch (pointActive.X)
            {
                case 0:
                    temp_row.PrerequisiteSkill0 = text;
                    break;
                case 1:
                    temp_row.PrerequisiteSkill1 = text;
                    break;
                case 2:
                    temp_row.PrerequisiteSkill2 = text;
                    break;
                case 3:
                    temp_row.PrerequisiteSkill3 = text;
                    break;
            }
        }

        private void comboMaxValue_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboMaxValue.Text != "")
            {
                UpdateTreeSkillMaxValue(comboMaxValue.Text);
                event_TreeDataChange();
            }
        }

        void UpdateTreeSkillMaxValue(string text)
        {
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited = true;

            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[pointActive.Y];

            switch (pointActive.X)
            {
                case 0:
                    temp_row.MaxValue0 = Convert.ToInt32(text);
                    break;
                case 1:
                    temp_row.MaxValue0 = Convert.ToInt32(text);
                    break;
                case 2:
                    temp_row.MaxValue2 = Convert.ToInt32(text);
                    break;
                case 3:
                    temp_row.MaxValue3 = Convert.ToInt32(text);
                    break;
            }
        }

        private void txtCaption_TextChanged(object sender, EventArgs e)
        {
            if (txtCaption.Text != "null")
            {
                UpdateTreeSkillCaption(txtCaption.Text);
                event_TreeDataChange();
            }
        }

        void UpdateTreeSkillCaption(string text)
        {
            grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited = true;
            List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
            switch (i_tabActive)
            {
                case 0:
                    temp_list = Tree.SkillTreePage0;
                    break;
                case 1:
                    temp_list = Tree.SkillTreePage1;
                    break;
                case 2:
                    temp_list = Tree.SkillTreePage2;
                    break;
            }

            SkillTreeRow temp_row = temp_list[pointActive.Y];

            switch (pointActive.X)
            {
                case 0:
                    temp_row.Caption0 = text;
                    break;
                case 1:
                    temp_row.Caption1 = text;
                    break;
                case 2:
                    temp_row.Caption2 = text;
                    break;
                case 3:
                    temp_row.Caption3 = text;
                    break;
            }
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            if (!b_controls_enabled)
            {
                b_controls_enabled = true;
                SwitchAllEnabledStates(b_controls_enabled);
            }
                OpenFileDialog ofd = new OpenFileDialog();
                if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    Tree = XML_ReaderWriter.Read<SkillTreeData>(ofd.FileName);
                    ResetInput();
                    event_TreeDataChange();
                    TabsSkillTree.SelectedIndex = 0;
                }
                WipeAllEditedInformation();
            }

        private void btnSave_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            {
                if (sfd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    XML_ReaderWriter.Write<SkillTreeData>(Tree, sfd.FileName);
                }
            }
        }

        private void btnImportText_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                try
                {
                    StreamReader reader = new StreamReader(ofd.FileName);

                    txt_entries.Clear();

                    bool b_first_line = true;
                    string s_line;
                    while ((s_line = reader.ReadLine()) != "groups")
                    {
                        if (b_first_line)
                        {
                            Tree.SkillTreeTitle = s_line;
                            b_first_line = false;
                        }
                        else
                        {
                            if (s_line == "name")
                            {
                                TextFileEntry entry = new TextFileEntry();
                                entry.name = reader.ReadLine();
                                entry.casttime = "None";
                                bool b_drop = false;
                                while ((s_line = reader.ReadLine()) != "group")
                                {
                                    switch (s_line)
                                    {
                                        case "type":
                                            entry.type = reader.ReadLine();
                                            break;
                                        case "castTime":
                                            entry.casttime = reader.ReadLine();
                                            break;
                                        case "description":
                                            string des = "";
                                            while ((s_line = reader.ReadLine()) != "group")
                                            {
                                                des += s_line + " \\ ";
                                            }
                                            entry.description = des;
                                            //Hit 'group', so drop out
                                            b_drop = true;
                                            break;
                                    }

                                    if (b_drop) break;
                                }

                                txt_entries.Add(entry);
                            }
                        }
                    }
                    reader.ReadLine();
                    Tree.SkillTreePageName0 = reader.ReadLine();
                    reader.ReadLine();
                    Tree.SkillTreePageName1 = reader.ReadLine();
                    reader.ReadLine();
                    Tree.SkillTreePageName2 = reader.ReadLine();

                    reader.Close();

                    WipeAllEditedInformation();
                    //State = ProgramState.ImportingFromTextFile;

                    //Turn everything off, then turn back on what need
                    SwitchAllEnabledStates(false);

                    btnNew.Enabled = false;
                    btnLoad.Enabled = false;

                    btnImportText.Enabled = false;
                    btnStartImport.Enabled = true;
                    btnStartImport.Visible = true;
                    btnEndImport.Enabled = false;
                    btnEndImport.Visible = true;

                    TabsSkillTree.Enabled = true;

                    lblImport.Enabled = true;
                    lblImport.Visible = true;

                    SetLabelImportText();

                    event_TreeDataChange();
                }
                catch
                {
                    MessageBox.Show("Failed to load file", "You ****ed it");
                }
            }
        }

        void SetLabelImportText()
        {
            int i = txt_entries.Count;
            if (i > 0)
                lblImport.Text = i.ToString() + " Remaining. Next : " + txt_entries[0].name;
            else
                lblImport.Text = "None Remaining";
        }

        void ProcessNextItemFromTextFile()
        {
            if (grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited)
            {
                if (txt_entries.Count > 0)
                {
                    TextFileEntry entry = txt_entries[0];
                    txt_entries.RemoveAt(0);

                    List<SkillTreeRow> temp_list = new List<SkillTreeRow>();
                    switch (i_tabActive)
                    {
                        case 0:
                            temp_list = Tree.SkillTreePage0;
                            break;
                        case 1:
                            temp_list = Tree.SkillTreePage1;
                            break;
                        case 2:
                            temp_list = Tree.SkillTreePage2;
                            break;
                    }

                    SkillTreeRow temp_row = temp_list[pointActive.Y];

                    switch (pointActive.X)
                    {
                        case 0:
                            temp_row.Name0 = entry.name;
                            temp_row.Caption0 = entry.type + ":" + entry.casttime + ":" + entry.description;
                            break;
                        case 1:
                            temp_row.Name1 = entry.name;
                            temp_row.Caption1 = entry.type + ":" + entry.casttime + ":" + entry.description;
                            break;
                        case 2:
                            temp_row.Name2 = entry.name;
                            temp_row.Caption2 = entry.type + ":" + entry.casttime + ":" + entry.description;
                            break;
                        case 3:
                            temp_row.Name3 = entry.name;
                            temp_row.Caption3 = entry.type + ":" + entry.casttime + ":" + entry.description;
                            break;
                    }

                    event_TreeDataChange();

                    grid[i_tabActive].skillIcons[pointActive.X, pointActive.Y].b_Edited = false;

                    SetLabelImportText();
                }
                else
                {
                    MessageBox.Show("No More Entries, Stop Placement", "Uberfool");
                }
            }
            else
            {
                MessageBox.Show("I will not let you overwrite a fresh jimmy!", "Uberfool");
            }
        }

        private void btnStartImport_Click(object sender, EventArgs e)
        {
            if (State == ProgramState.Normal)
            {
                State = ProgramState.ImportingFromTextFile;
                btnStartImport.Enabled = false;
                btnEndImport.Enabled = true;
            }
        }

        private void btnEndImport_Click(object sender, EventArgs e)
        {
            txt_entries.Clear();
            State = ProgramState.Normal;
            btnEndImport.Enabled = false;
            btnEndImport.Visible = false;
            btnStartImport.Enabled = false;
            btnStartImport.Visible = false;

            SwitchAllEnabledStates(true);
            btnNew.Enabled = true;
            btnLoad.Enabled = true;

            SetLabelImportText();
            lblImport.Visible = false;
        }

        void WipeAllEditedInformation()
        {
            for (int i = 0; i < 3; i++)
            {
                if (grid[i].skillIcons[0, 0] != null)
                {
                    for (int y = 0; y < 7; y++)
                    {
                        for (int x = 0; x < 4; x++)
                        {
                            grid[i].skillIcons[x, y].b_Edited = true;
                        }
                    }
                }
            }
        }
    }
}