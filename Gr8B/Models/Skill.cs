using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class Skill
{
    [Key]
    public long RecId { get; set; }

    public string SkillCode { get; set; } = null!;

    public string SkillName { get; set; } = null!;

    public string? Category { get; set; }

    public string? Description { get; set; }

    public virtual ICollection<EmployeeSkill> EmployeeSkills { get; set; } = new List<EmployeeSkill>();
}
