using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace RemoteControl.Services;

public static partial class InputValidation
{
    /// <summary>
    /// Validates that a hostname is safe to use in UNC paths, WMI scopes, and registry operations.
    /// Accepts DNS hostnames (RFC 1123) and IPv4/IPv6 addresses.
    /// Rejects path traversal, UNC injection, and special characters.
    /// </summary>
    public static bool IsValidHostname(string hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return false;

        // Reject anything with path separators or UNC indicators
        if (hostname.Contains('\\') || hostname.Contains('/') ||
            hostname.Contains(':') && !IsIPv6(hostname))
            return false;

        // Max length per DNS spec
        if (hostname.Length > 253)
            return false;

        // Accept valid IP addresses
        if (IPAddress.TryParse(hostname, out _))
            return true;

        // Validate as DNS hostname (RFC 1123): alphanumeric + hyphens + dots
        return HostnameRegex().IsMatch(hostname);
    }

    /// <summary>
    /// Validates that a domain name is safe to use in LDAP connection strings.
    /// </summary>
    public static bool IsValidDomainName(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;

        if (domain.Length > 255)
            return false;

        // Reject anything that could break LDAP URIs
        if (domain.Contains('/') || domain.Contains('\\') ||
            domain.Contains(':') || domain.Contains(' '))
            return false;

        return DomainRegex().IsMatch(domain);
    }

    /// <summary>
    /// Escapes special characters in LDAP filter values per RFC 4515.
    /// </summary>
    public static string EscapeLdapFilter(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var sb = new StringBuilder(input.Length + 10);
        foreach (char c in input)
        {
            switch (c)
            {
                case '*':  sb.Append("\\2a"); break;
                case '(':  sb.Append("\\28"); break;
                case ')':  sb.Append("\\29"); break;
                case '\\': sb.Append("\\5c"); break;
                case '\0': sb.Append("\\00"); break;
                default:   sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    private static bool IsIPv6(string input)
    {
        return input.Contains(':') &&
               IPAddress.TryParse(input, out var addr) &&
               addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6;
    }

    [GeneratedRegex(@"^(?!-)[a-zA-Z0-9-]{1,63}(?<!-)(\.(?!-)[a-zA-Z0-9-]{1,63}(?<!-))*$")]
    private static partial Regex HostnameRegex();

    [GeneratedRegex(@"^(?!-)[a-zA-Z0-9-]{1,63}(?<!-)(\.(?!-)[a-zA-Z0-9-]{1,63}(?<!-))*$")]
    private static partial Regex DomainRegex();
}
