using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TOTR_SkillTreeCreator.SkillTree
{
    public class SkillTreeRow
    {
        public string Image0 { get; set; }
        public string Image1 { get; set; }
        public string Image2 { get; set; }
        public string Image3 { get; set; }
        public string Name0 { get; set; }
        public string Name1 { get; set; }
        public string Name2 { get; set; }
        public string Name3 { get; set; }
        public string Caption0 { get; set; }
        public string Caption1 { get; set; }
        public string Caption2 { get; set; }
        public string Caption3 { get; set; }
        public string BorderCount0 { get; set; }
        public string BorderCount1 { get; set; }
        public string BorderCount2 { get; set; }
        public string BorderCount3 { get; set; }
        public int MaxValue0 { get; set; }
        public int MaxValue1 { get; set; }
        public int MaxValue2 { get; set; }
        public int MaxValue3 { get; set; }
        public int CurrentValue0 { get; set; }
        public int CurrentValue1 { get; set; }
        public int CurrentValue2 { get; set; }
        public int CurrentValue3 { get; set; }
        public string PrerequisiteSkill0 { get; set; } // Three digit int representing {button number of prerequisite} {button row} {skill points needed} ie. 263
        public string PrerequisiteSkill1 { get; set; }
        public string PrerequisiteSkill2 { get; set; }
        public string PrerequisiteSkill3 { get; set; }
       
        public int RowNumber { get; set; }

        public SkillTreeRow() { }
    }

    public class SkillTreeData
    {
        public string SkillTreeTitle { get; set; }
        public string SkillTreePageName0 { get; set; }
        public string SkillTreePageName1 { get; set; }
        public string SkillTreePageName2 { get; set; }
        public List<SkillTreeRow> SkillTreePage0 { get; set; }
        public List<SkillTreeRow> SkillTreePage1 { get; set; }
        public List<SkillTreeRow> SkillTreePage2 { get; set; }

        public SkillTreeData() { }
    }
}
