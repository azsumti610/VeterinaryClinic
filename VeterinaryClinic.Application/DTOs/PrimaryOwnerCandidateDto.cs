using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs;

public sealed class PrimaryOwnerCandidateDto
{
    public string OwnerId { get; init; } = string.Empty;

    public string UserName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;
}