namespace Geimingas.Contracts;

/// <summary>A hypermedia link: what you can do next with a resource.</summary>
public record Link(string Rel, string Href, string Method);
