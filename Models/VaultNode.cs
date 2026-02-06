// MIT License - Copyright (c) 2026 Brad
// See LICENSE file for details

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SecretVault.Models;

/// <summary>
/// A node in the vault tree. Can contain child nodes (folders) and/or values (secrets).
/// </summary>
public class VaultNode
{
    /// <summary>
    /// Child nodes (subfolders/subprojects)
    /// </summary>
    [JsonPropertyName("children")]
    public Dictionary<string, VaultNode> Children { get; set; } = new();

    /// <summary>
    /// Key-value pairs at this node level
    /// </summary>
    [JsonPropertyName("values")]
    public Dictionary<string, string> Values { get; set; } = new();

    /// <summary>
    /// Optional description for this node
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

/// <summary>
/// Root vault structure
/// </summary>
public class Vault
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("root")]
    public VaultNode Root { get; set; } = new();
}
