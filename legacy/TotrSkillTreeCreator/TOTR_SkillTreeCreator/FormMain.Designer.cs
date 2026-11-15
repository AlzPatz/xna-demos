namespace TOTR_SkillTreeCreator
{
    partial class FormMain
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.tabPageTwo = new System.Windows.Forms.TabPage();
            this.tabPageOne = new System.Windows.Forms.TabPage();
            this.TabsSkillTree = new System.Windows.Forms.TabControl();
            this.tabPageThree = new System.Windows.Forms.TabPage();
            this.btnNew = new System.Windows.Forms.Button();
            this.txtSkillTreeTitle = new System.Windows.Forms.TextBox();
            this.txtPageNameOne = new System.Windows.Forms.TextBox();
            this.txtPageNameTwo = new System.Windows.Forms.TextBox();
            this.txtPageNameThree = new System.Windows.Forms.TextBox();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.btnNullSkill = new System.Windows.Forms.Button();
            this.txtCaption = new System.Windows.Forms.TextBox();
            this.label9 = new System.Windows.Forms.Label();
            this.comboMaxValue = new System.Windows.Forms.ComboBox();
            this.label8 = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.txtRequiredSkill = new System.Windows.Forms.TextBox();
            this.label6 = new System.Windows.Forms.Label();
            this.txtBorderCount = new System.Windows.Forms.TextBox();
            this.label5 = new System.Windows.Forms.Label();
            this.lblImageNumber = new System.Windows.Forms.Label();
            this.txtSkillName = new System.Windows.Forms.TextBox();
            this.label4 = new System.Windows.Forms.Label();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnLoad = new System.Windows.Forms.Button();
            this.btnImportText = new System.Windows.Forms.Button();
            this.lblImport = new System.Windows.Forms.Label();
            this.btnStartImport = new System.Windows.Forms.Button();
            this.btnEndImport = new System.Windows.Forms.Button();
            this.TabsSkillTree.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabPageTwo
            // 
            this.tabPageTwo.Location = new System.Drawing.Point(4, 22);
            this.tabPageTwo.Name = "tabPageTwo";
            this.tabPageTwo.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageTwo.Size = new System.Drawing.Size(250, 426);
            this.tabPageTwo.TabIndex = 1;
            this.tabPageTwo.Text = "Page Two";
            this.tabPageTwo.UseVisualStyleBackColor = true;
            // 
            // tabPageOne
            // 
            this.tabPageOne.Location = new System.Drawing.Point(4, 22);
            this.tabPageOne.Name = "tabPageOne";
            this.tabPageOne.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageOne.Size = new System.Drawing.Size(250, 426);
            this.tabPageOne.TabIndex = 0;
            this.tabPageOne.Text = "Page One";
            this.tabPageOne.UseVisualStyleBackColor = true;
            // 
            // TabsSkillTree
            // 
            this.TabsSkillTree.Controls.Add(this.tabPageOne);
            this.TabsSkillTree.Controls.Add(this.tabPageTwo);
            this.TabsSkillTree.Controls.Add(this.tabPageThree);
            this.TabsSkillTree.Enabled = false;
            this.TabsSkillTree.Location = new System.Drawing.Point(243, 60);
            this.TabsSkillTree.Name = "TabsSkillTree";
            this.TabsSkillTree.SelectedIndex = 0;
            this.TabsSkillTree.Size = new System.Drawing.Size(258, 452);
            this.TabsSkillTree.TabIndex = 0;
            this.TabsSkillTree.TabStop = false;
            this.TabsSkillTree.SelectedIndexChanged += new System.EventHandler(this.TabsSkillTree_SelectedIndexChanged);
            // 
            // tabPageThree
            // 
            this.tabPageThree.Location = new System.Drawing.Point(4, 22);
            this.tabPageThree.Name = "tabPageThree";
            this.tabPageThree.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageThree.Size = new System.Drawing.Size(250, 426);
            this.tabPageThree.TabIndex = 2;
            this.tabPageThree.Text = "Page Three";
            this.tabPageThree.UseVisualStyleBackColor = true;
            // 
            // btnNew
            // 
            this.btnNew.Location = new System.Drawing.Point(12, 12);
            this.btnNew.Name = "btnNew";
            this.btnNew.Size = new System.Drawing.Size(75, 23);
            this.btnNew.TabIndex = 100;
            this.btnNew.TabStop = false;
            this.btnNew.Text = "New Tree";
            this.btnNew.UseVisualStyleBackColor = true;
            this.btnNew.Click += new System.EventHandler(this.btnNew_Click);
            // 
            // txtSkillTreeTitle
            // 
            this.txtSkillTreeTitle.Enabled = false;
            this.txtSkillTreeTitle.Location = new System.Drawing.Point(20, 19);
            this.txtSkillTreeTitle.Name = "txtSkillTreeTitle";
            this.txtSkillTreeTitle.Size = new System.Drawing.Size(199, 20);
            this.txtSkillTreeTitle.TabIndex = 1;
            this.txtSkillTreeTitle.Text = "Enter Skill Tree Title";
            this.txtSkillTreeTitle.TextChanged += new System.EventHandler(this.txtSkillTreeTitle_TextChanged);
            // 
            // txtPageNameOne
            // 
            this.txtPageNameOne.Enabled = false;
            this.txtPageNameOne.Location = new System.Drawing.Point(69, 19);
            this.txtPageNameOne.Name = "txtPageNameOne";
            this.txtPageNameOne.Size = new System.Drawing.Size(150, 20);
            this.txtPageNameOne.TabIndex = 2;
            this.txtPageNameOne.Text = "Enter Page Name One";
            this.txtPageNameOne.TextChanged += new System.EventHandler(this.txtPageNameOne_TextChanged);
            // 
            // txtPageNameTwo
            // 
            this.txtPageNameTwo.Enabled = false;
            this.txtPageNameTwo.Location = new System.Drawing.Point(69, 45);
            this.txtPageNameTwo.Name = "txtPageNameTwo";
            this.txtPageNameTwo.Size = new System.Drawing.Size(150, 20);
            this.txtPageNameTwo.TabIndex = 3;
            this.txtPageNameTwo.Text = "Enter Page Name Two";
            this.txtPageNameTwo.TextChanged += new System.EventHandler(this.txtPageNameTwo_TextChanged);
            // 
            // txtPageNameThree
            // 
            this.txtPageNameThree.Enabled = false;
            this.txtPageNameThree.Location = new System.Drawing.Point(69, 71);
            this.txtPageNameThree.Name = "txtPageNameThree";
            this.txtPageNameThree.Size = new System.Drawing.Size(150, 20);
            this.txtPageNameThree.TabIndex = 4;
            this.txtPageNameThree.Text = "Enter Page Name Three";
            this.txtPageNameThree.TextChanged += new System.EventHandler(this.txtPageNameThree_TextChanged);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.label3);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.txtPageNameOne);
            this.groupBox1.Controls.Add(this.txtPageNameThree);
            this.groupBox1.Controls.Add(this.txtPageNameTwo);
            this.groupBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBox1.Location = new System.Drawing.Point(12, 113);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(225, 100);
            this.groupBox1.TabIndex = 6;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Skill Page Names";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(22, 74);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(41, 13);
            this.label3.TabIndex = 10;
            this.label3.Text = "Page 3";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(22, 48);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(41, 13);
            this.label2.TabIndex = 9;
            this.label2.Text = "Page 2";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(22, 22);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(41, 13);
            this.label1.TabIndex = 8;
            this.label1.Text = "Page 1";
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.txtSkillTreeTitle);
            this.groupBox2.Location = new System.Drawing.Point(12, 60);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(225, 47);
            this.groupBox2.TabIndex = 7;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Skill Tree Title";
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.btnNullSkill);
            this.groupBox3.Controls.Add(this.txtCaption);
            this.groupBox3.Controls.Add(this.label9);
            this.groupBox3.Controls.Add(this.comboMaxValue);
            this.groupBox3.Controls.Add(this.label8);
            this.groupBox3.Controls.Add(this.label7);
            this.groupBox3.Controls.Add(this.txtRequiredSkill);
            this.groupBox3.Controls.Add(this.label6);
            this.groupBox3.Controls.Add(this.txtBorderCount);
            this.groupBox3.Controls.Add(this.label5);
            this.groupBox3.Controls.Add(this.lblImageNumber);
            this.groupBox3.Controls.Add(this.txtSkillName);
            this.groupBox3.Controls.Add(this.label4);
            this.groupBox3.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBox3.Location = new System.Drawing.Point(12, 219);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(225, 293);
            this.groupBox3.TabIndex = 7;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "Selected Skill Data Input";
            // 
            // btnNullSkill
            // 
            this.btnNullSkill.Enabled = false;
            this.btnNullSkill.Font = new System.Drawing.Font("Microsoft Sans Serif", 6F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnNullSkill.Location = new System.Drawing.Point(164, 19);
            this.btnNullSkill.Name = "btnNullSkill";
            this.btnNullSkill.Size = new System.Drawing.Size(54, 17);
            this.btnNullSkill.TabIndex = 21;
            this.btnNullSkill.TabStop = false;
            this.btnNullSkill.Text = "Null Skill";
            this.btnNullSkill.UseVisualStyleBackColor = true;
            this.btnNullSkill.Click += new System.EventHandler(this.btnNullSkill_Click);
            // 
            // txtCaption
            // 
            this.txtCaption.Enabled = false;
            this.txtCaption.Location = new System.Drawing.Point(69, 149);
            this.txtCaption.Multiline = true;
            this.txtCaption.Name = "txtCaption";
            this.txtCaption.Size = new System.Drawing.Size(150, 138);
            this.txtCaption.TabIndex = 9;
            this.txtCaption.Text = "Enter Move Caption";
            this.txtCaption.TextChanged += new System.EventHandler(this.txtCaption_TextChanged);
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(20, 149);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(43, 13);
            this.label9.TabIndex = 20;
            this.label9.Text = "Caption";
            // 
            // comboMaxValue
            // 
            this.comboMaxValue.Enabled = false;
            this.comboMaxValue.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.comboMaxValue.FormattingEnabled = true;
            this.comboMaxValue.Items.AddRange(new object[] {
            "1",
            "2",
            "3",
            "4",
            "5",
            "6",
            "7",
            "8",
            "9",
            "10"});
            this.comboMaxValue.Location = new System.Drawing.Point(69, 122);
            this.comboMaxValue.Name = "comboMaxValue";
            this.comboMaxValue.Size = new System.Drawing.Size(55, 21);
            this.comboMaxValue.TabIndex = 8;
            this.comboMaxValue.Text = "1";
            this.comboMaxValue.SelectedIndexChanged += new System.EventHandler(this.comboMaxValue_SelectedIndexChanged);
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(7, 123);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(57, 13);
            this.label8.TabIndex = 18;
            this.label8.Text = "Max Value";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(11, 97);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(52, 13);
            this.label7.TabIndex = 16;
            this.label7.Text = "Req. Skill";
            // 
            // txtRequiredSkill
            // 
            this.txtRequiredSkill.Enabled = false;
            this.txtRequiredSkill.Location = new System.Drawing.Point(69, 94);
            this.txtRequiredSkill.MaxLength = 3;
            this.txtRequiredSkill.Name = "txtRequiredSkill";
            this.txtRequiredSkill.Size = new System.Drawing.Size(29, 20);
            this.txtRequiredSkill.TabIndex = 7;
            this.txtRequiredSkill.Text = "000";
            this.txtRequiredSkill.TextChanged += new System.EventHandler(this.txtRequiredSkill_TextChanged);
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(20, 71);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(43, 13);
            this.label6.TabIndex = 14;
            this.label6.Text = "Borders";
            // 
            // txtBorderCount
            // 
            this.txtBorderCount.Enabled = false;
            this.txtBorderCount.Location = new System.Drawing.Point(69, 68);
            this.txtBorderCount.MaxLength = 4;
            this.txtBorderCount.Name = "txtBorderCount";
            this.txtBorderCount.Size = new System.Drawing.Size(150, 20);
            this.txtBorderCount.TabIndex = 6;
            this.txtBorderCount.Text = "0000";
            this.txtBorderCount.TextChanged += new System.EventHandler(this.txtBorderCount_TextChanged);
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(7, 45);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(57, 13);
            this.label5.TabIndex = 12;
            this.label5.Text = "Skill Name";
            // 
            // lblImageNumber
            // 
            this.lblImageNumber.AutoSize = true;
            this.lblImageNumber.Location = new System.Drawing.Point(70, 21);
            this.lblImageNumber.Name = "lblImageNumber";
            this.lblImageNumber.Size = new System.Drawing.Size(14, 13);
            this.lblImageNumber.TabIndex = 12;
            this.lblImageNumber.Text = "#";
            // 
            // txtSkillName
            // 
            this.txtSkillName.Enabled = false;
            this.txtSkillName.Location = new System.Drawing.Point(69, 42);
            this.txtSkillName.Name = "txtSkillName";
            this.txtSkillName.Size = new System.Drawing.Size(150, 20);
            this.txtSkillName.TabIndex = 5;
            this.txtSkillName.Text = "Enter Skill Name";
            this.txtSkillName.TextChanged += new System.EventHandler(this.txtSkillName_TextChanged);
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(27, 21);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(36, 13);
            this.label4.TabIndex = 11;
            this.label4.Text = "Image";
            // 
            // btnSave
            // 
            this.btnSave.Enabled = false;
            this.btnSave.Location = new System.Drawing.Point(176, 12);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(75, 23);
            this.btnSave.TabIndex = 102;
            this.btnSave.TabStop = false;
            this.btnSave.Text = "Save Tree";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // btnLoad
            // 
            this.btnLoad.Location = new System.Drawing.Point(95, 12);
            this.btnLoad.Name = "btnLoad";
            this.btnLoad.Size = new System.Drawing.Size(75, 23);
            this.btnLoad.TabIndex = 101;
            this.btnLoad.TabStop = false;
            this.btnLoad.Text = "Load Tree";
            this.btnLoad.UseVisualStyleBackColor = true;
            this.btnLoad.Click += new System.EventHandler(this.btnLoad_Click);
            // 
            // btnImportText
            // 
            this.btnImportText.Enabled = false;
            this.btnImportText.Location = new System.Drawing.Point(257, 12);
            this.btnImportText.Name = "btnImportText";
            this.btnImportText.Size = new System.Drawing.Size(75, 23);
            this.btnImportText.TabIndex = 104;
            this.btnImportText.TabStop = false;
            this.btnImportText.Text = "Import .txt";
            this.btnImportText.UseVisualStyleBackColor = true;
            this.btnImportText.Click += new System.EventHandler(this.btnImportText_Click);
            // 
            // lblImport
            // 
            this.lblImport.AutoSize = true;
            this.lblImport.Location = new System.Drawing.Point(244, 41);
            this.lblImport.Name = "lblImport";
            this.lblImport.Size = new System.Drawing.Size(112, 13);
            this.lblImport.TabIndex = 105;
            this.lblImport.Text = "Placement Information";
            this.lblImport.Visible = false;
            // 
            // btnStartImport
            // 
            this.btnStartImport.Location = new System.Drawing.Point(338, 12);
            this.btnStartImport.Name = "btnStartImport";
            this.btnStartImport.Size = new System.Drawing.Size(75, 23);
            this.btnStartImport.TabIndex = 106;
            this.btnStartImport.TabStop = false;
            this.btnStartImport.Text = "Start Placing";
            this.btnStartImport.UseVisualStyleBackColor = true;
            this.btnStartImport.Visible = false;
            this.btnStartImport.Click += new System.EventHandler(this.btnStartImport_Click);
            // 
            // btnEndImport
            // 
            this.btnEndImport.Enabled = false;
            this.btnEndImport.Location = new System.Drawing.Point(419, 12);
            this.btnEndImport.Name = "btnEndImport";
            this.btnEndImport.Size = new System.Drawing.Size(75, 23);
            this.btnEndImport.TabIndex = 107;
            this.btnEndImport.TabStop = false;
            this.btnEndImport.Text = "Stop Placing";
            this.btnEndImport.UseVisualStyleBackColor = true;
            this.btnEndImport.Visible = false;
            this.btnEndImport.Click += new System.EventHandler(this.btnEndImport_Click);
            // 
            // FormMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(515, 522);
            this.Controls.Add(this.btnEndImport);
            this.Controls.Add(this.btnStartImport);
            this.Controls.Add(this.lblImport);
            this.Controls.Add(this.btnImportText);
            this.Controls.Add(this.btnLoad);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.btnNew);
            this.Controls.Add(this.TabsSkillTree);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "FormMain";
            this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide;
            this.Text = "TOTR : Skill Tree Creator";
            this.TabsSkillTree.ResumeLayout(false);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TabPage tabPageTwo;
        private System.Windows.Forms.TabPage tabPageOne;
        private System.Windows.Forms.TabControl TabsSkillTree;
        private System.Windows.Forms.TabPage tabPageThree;
        private System.Windows.Forms.Button btnNew;
        private System.Windows.Forms.TextBox txtSkillTreeTitle;
        private System.Windows.Forms.TextBox txtPageNameOne;
        private System.Windows.Forms.TextBox txtPageNameTwo;
        private System.Windows.Forms.TextBox txtPageNameThree;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.TextBox txtBorderCount;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label lblImageNumber;
        private System.Windows.Forms.TextBox txtSkillName;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox txtRequiredSkill;
        private System.Windows.Forms.TextBox txtCaption;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.ComboBox comboMaxValue;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnLoad;
        private System.Windows.Forms.Button btnNullSkill;
        private System.Windows.Forms.Button btnImportText;
        private System.Windows.Forms.Label lblImport;
        private System.Windows.Forms.Button btnStartImport;
        private System.Windows.Forms.Button btnEndImport;

    }
}

