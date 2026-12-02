using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace LightJsonTests;

public enum GeneratedCoverageStatus {
    Draft,
    Active,
    Suspended,
    Done
}

[Flags]
public enum GeneratedCoverageFlags {
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4
}

public sealed record GeneratedCoveragePerson {
    public string? Name { get; init; }
    public int Age { get; init; }
    public bool Active { get; init; }
    public double Score { get; init; }
    public string [] Tags { get; init; } = [];
    public GeneratedCoverageAddress? Address { get; init; }
}

public sealed record GeneratedCoverageAddress {
    public string? City { get; init; }
    public string? Zip { get; init; }
}

public sealed record GeneratedCoverageContainer {
    public Guid Id { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateOnly DueDate { get; init; }
    public TimeOnly Time { get; init; }
    public TimeSpan Duration { get; init; }
    public Uri? Link { get; init; }
    public byte [] Payload { get; init; } = [];
    public Dictionary<string, int> Scores { get; init; } = [];
    public List<GeneratedCoveragePerson> People { get; init; } = [];
    public GeneratedCoverageStatus Status { get; init; }
}

public sealed class GeneratedCoverageAotModel {
    public string? Name { get; set; }
    public int Count { get; set; }
    public bool Enabled { get; set; }
    public GeneratedCoverageAotNested? Nested { get; set; }
}

public sealed class GeneratedCoverageAotNested {
    public string? Code { get; set; }
    public decimal Amount { get; set; }
}

public sealed class GeneratedCoverageUnmappedModel {
    public string? Name { get; set; }
}

[JsonSerializable ( typeof ( GeneratedCoverageAotModel ) )]
[JsonSerializable ( typeof ( GeneratedCoverageAotNested ) )]
[JsonSerializable ( typeof ( List<GeneratedCoverageAotModel> ) )]
[JsonSerializable ( typeof ( Dictionary<string, GeneratedCoverageAotModel> ) )]
internal partial class GeneratedCoverageJsonContext : JsonSerializerContext {
}
