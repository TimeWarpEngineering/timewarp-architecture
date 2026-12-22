#region Purpose
// Renders untrusted markdown (feedback bodies, Ask replies) safely: CommonMark structure, no raw
// HTML, links only when SafeMarkdownPolicy allows them, images only from the caller's allow-list.
#endregion

#region Design
// The component walks the Markdig AST into the render tree. Text always goes through
// AddContent and URLs through AddAttribute, so Blazor escapes both. There is no MarkupString.
// Raw HTML is off at parse time; an HtmlInline that still appears renders as text, and an
// HtmlBlock renders nothing.
// A refused link renders its text only. A refused image renders as a plain link when the URL
// is a safe link, else as its alt text. An allowed image is a MarkdownImage, which swaps to an
// "image unavailable" placeholder when the load fails. MissingFileSources (task 522) names URLs
// whose file the server reports as gone: an image or a link to one renders MissingFile (the file
// name and "file no longer stored") instead, checked before the image allow-list and the link
// policy, so the browser never requests it. Soft line breaks render as <br> by default
// because feedback bodies are typed as plain text, where a newline means a new line;
// SoftBreaksAsSpaces gives standard CommonMark (a space) for model-written text such as Ask.
// The defaults keep plain anchors. OnAppLinkClick, when set, takes app-relative (/path) links:
// the anchor keeps its href, the click is prevented, and the caller dispatches its routing State
// action, so the component never navigates itself. ExternalLinksInNewTab adds target="_blank" to
// http(s) links; rel already carries noopener noreferrer. Text in progress (an open **, a half
// link, an open fence) is valid CommonMark input, so a streaming caller just passes the new text.
// Each child renders inside its own region so the fixed sequence numbers diff correctly.
// TWA0050 (task 506): OpenAnchor carries the one opt-out. The url is content, not app code; an
// app link already goes through OnAppLinkClick when the caller sets it, and the default keeps a
// plain anchor because feedback bodies link to attachment downloads the client router cannot take.
// MissingFileSources: URLs whose file is no longer stored, mapped to the file name to show. An
// image or link to one renders MissingFile.
// OnAppLinkClick: When set, app-relative links call this with their URL instead of following the href.
// SoftBreaksAsSpaces: Render a soft line break as a space (CommonMark) instead of a line break.
#endregion

namespace TimeWarp.Architecture.Components;

public sealed class SafeMarkdown : ComponentBase
{
  private static readonly IReadOnlySet<string> NoImagesReadOnlySet = new HashSet<string>();

  [Parameter] public string? Markdown { get; set; }

  [Parameter] public IReadOnlySet<string>? AllowedImageSourcesReadOnlySet { get; set; }

  [Parameter] public IReadOnlyDictionary<string, string>? MissingFileSources { get; set; }

  [Parameter] public string? DataQa { get; set; }

  [Parameter] public EventCallback<string> OnAppLinkClick { get; set; }

  [Parameter] public bool ExternalLinksInNewTab { get; set; }

  [Parameter] public bool SoftBreaksAsSpaces { get; set; }

  private IReadOnlySet<string> AllowedImagesReadOnlySet => AllowedImageSourcesReadOnlySet ?? NoImagesReadOnlySet;

  protected override void BuildRenderTree(RenderTreeBuilder builder)
  {
    builder.OpenElement(0, "div");
    builder.AddAttribute(1, "class", "safe-markdown");
    builder.AddAttribute(2, "data-qa", DataQa);
    RenderBlocks(builder, SafeMarkdownPolicy.Parse(Markdown));
    builder.CloseElement();
  }

  private void RenderBlocks(RenderTreeBuilder renderTreeBuilder, ContainerBlock containerBlock)
  {
    foreach (Block block in containerBlock)
    {
      renderTreeBuilder.OpenRegion(10);
      RenderBlock(renderTreeBuilder, block);
      renderTreeBuilder.CloseRegion();
    }
  }

  private void RenderBlock(RenderTreeBuilder renderTreeBuilder, Block block)
  {
    switch (block)
    {
      case HeadingBlock headingBlock:
        renderTreeBuilder.OpenElement(20, "h" + Math.Clamp(headingBlock.Level + 2, 3, 6));
        RenderInlines(renderTreeBuilder, headingBlock.Inline);
        renderTreeBuilder.CloseElement();
        break;
      case ParagraphBlock paragraphBlock:
        renderTreeBuilder.OpenElement(21, "p");
        RenderInlines(renderTreeBuilder, paragraphBlock.Inline);
        renderTreeBuilder.CloseElement();
        break;
      case QuoteBlock quoteBlock:
        renderTreeBuilder.OpenElement(22, "blockquote");
        RenderBlocks(renderTreeBuilder, quoteBlock);
        renderTreeBuilder.CloseElement();
        break;
      case ListBlock listBlock:
        renderTreeBuilder.OpenElement(23, listBlock.IsOrdered ? "ol" : "ul");
        if (listBlock.IsOrdered && int.TryParse(listBlock.OrderedStart, out int start) && start != 1)
        {
          renderTreeBuilder.AddAttribute(24, "start", start);
        }

        RenderBlocks(renderTreeBuilder, listBlock);
        renderTreeBuilder.CloseElement();
        break;
      case ListItemBlock listItemBlock:
        renderTreeBuilder.OpenElement(25, "li");
        RenderBlocks(renderTreeBuilder, listItemBlock);
        renderTreeBuilder.CloseElement();
        break;
      case ThematicBreakBlock:
        renderTreeBuilder.OpenElement(26, "hr");
        renderTreeBuilder.CloseElement();
        break;
      case CodeBlock codeBlock:
        renderTreeBuilder.OpenElement(27, "pre");
        renderTreeBuilder.OpenElement(28, "code");
        renderTreeBuilder.AddContent(29, codeBlock.Lines.Lines is null
          ? ""
          : string.Join('\n', codeBlock.Lines.Lines.Take(codeBlock.Lines.Count).Select(static stringLine => stringLine.ToString())));
        renderTreeBuilder.CloseElement();
        renderTreeBuilder.CloseElement();
        break;
      case LeafBlock leafBlock when leafBlock.Inline is not null:
        renderTreeBuilder.OpenElement(30, "p");
        RenderInlines(renderTreeBuilder, leafBlock.Inline);
        renderTreeBuilder.CloseElement();
        break;
      case ContainerBlock nestedContainerBlock:
        RenderBlocks(renderTreeBuilder, nestedContainerBlock);
        break;
      default:
        break;
    }
  }

  private void RenderInlines(RenderTreeBuilder renderTreeBuilder, ContainerInline? containerInline)
  {
    if (containerInline is null)
    {
      return;
    }

    foreach (Inline inline in containerInline)
    {
      renderTreeBuilder.OpenRegion(40);
      RenderInline(renderTreeBuilder, inline);
      renderTreeBuilder.CloseRegion();
    }
  }

  private void RenderInline(RenderTreeBuilder renderTreeBuilder, Inline inline)
  {
    switch (inline)
    {
      case LiteralInline literalInline:
        renderTreeBuilder.AddContent(50, literalInline.Content.ToString());
        break;
      case CodeInline codeInline:
        renderTreeBuilder.OpenElement(51, "code");
        renderTreeBuilder.AddContent(52, codeInline.Content);
        renderTreeBuilder.CloseElement();
        break;
      case LineBreakInline { IsHard: false } when SoftBreaksAsSpaces:
        renderTreeBuilder.AddContent(58, " ");
        break;
      case LineBreakInline:
        renderTreeBuilder.OpenElement(53, "br");
        renderTreeBuilder.CloseElement();
        break;
      case HtmlEntityInline htmlEntityInline:
        renderTreeBuilder.AddContent(54, htmlEntityInline.Transcoded.ToString());
        break;
      case HtmlInline htmlInline:
        renderTreeBuilder.AddContent(55, htmlInline.Tag);
        break;
      case AutolinkInline autolinkInline:
        RenderAutolink(renderTreeBuilder, autolinkInline);
        break;
      case EmphasisInline emphasisInline:
        renderTreeBuilder.OpenElement(56, emphasisInline.DelimiterCount >= 2 ? "strong" : "em");
        RenderInlines(renderTreeBuilder, emphasisInline);
        renderTreeBuilder.CloseElement();
        break;
      case LinkInline { IsImage: true } imageLinkInline:
        RenderImage(renderTreeBuilder, imageLinkInline);
        break;
      case LinkInline linkInline:
        RenderLink(renderTreeBuilder, linkInline);
        break;
      case ContainerInline nestedContainerInline:
        RenderInlines(renderTreeBuilder, nestedContainerInline);
        break;
      default:
        renderTreeBuilder.AddContent(57, inline.ToString());
        break;
    }
  }

  private void RenderAutolink(RenderTreeBuilder renderTreeBuilder, AutolinkInline autolinkInline)
  {
    if (!autolinkInline.IsEmail && SafeMarkdownPolicy.IsSafeLink(autolinkInline.Url))
    {
      OpenAnchor(renderTreeBuilder, autolinkInline.Url);
      renderTreeBuilder.AddContent(60, autolinkInline.Url);
      renderTreeBuilder.CloseElement();
    }
    else
    {
      renderTreeBuilder.AddContent(61, autolinkInline.Url);
    }
  }

  private void RenderLink(RenderTreeBuilder renderTreeBuilder, LinkInline linkInline)
  {
    if (TryRenderMissingFile(renderTreeBuilder, linkInline.Url))
    {
      return;
    }

    bool safe = SafeMarkdownPolicy.IsSafeLink(linkInline.Url);
    if (safe)
    {
      OpenAnchor(renderTreeBuilder, linkInline.Url!);
    }

    RenderInlines(renderTreeBuilder, linkInline);
    if (safe)
    {
      renderTreeBuilder.CloseElement();
    }
  }

  private void RenderImage(RenderTreeBuilder renderTreeBuilder, LinkInline imageLinkInline)
  {
    string alt = AltText(imageLinkInline);
    if (TryRenderMissingFile(renderTreeBuilder, imageLinkInline.Url))
    {
      return;
    }

    if (SafeMarkdownPolicy.IsAllowedImage(imageLinkInline.Url, AllowedImagesReadOnlySet))
    {
      renderTreeBuilder.OpenComponent<MarkdownImage>(70);
      renderTreeBuilder.AddComponentParameter(71, nameof(MarkdownImage.Src), imageLinkInline.Url);
      renderTreeBuilder.AddComponentParameter(72, nameof(MarkdownImage.Alt), alt);
      renderTreeBuilder.CloseComponent();
    }
    else if (SafeMarkdownPolicy.IsSafeLink(imageLinkInline.Url))
    {
      OpenAnchor(renderTreeBuilder, imageLinkInline.Url!);
      renderTreeBuilder.AddContent(73, alt.Length > 0 ? alt : imageLinkInline.Url);
      renderTreeBuilder.CloseElement();
    }
    else
    {
      renderTreeBuilder.AddContent(74, alt);
    }
  }

  private bool TryRenderMissingFile(RenderTreeBuilder renderTreeBuilder, string? url)
  {
    if (url is null || MissingFileSources is null || !MissingFileSources.TryGetValue(url, out string? fileName))
    {
      return false;
    }

    renderTreeBuilder.OpenComponent<MissingFile>(90);
    renderTreeBuilder.AddComponentParameter(91, nameof(MissingFile.FileName), fileName);
    renderTreeBuilder.CloseComponent();
    return true;
  }

  [DirectComponentSideEffect("Links come from untrusted markdown content. An app-relative link is handed to OnAppLinkClick when the caller sets it, and the default anchor serves attachment downloads the client router cannot route.")]
  private void OpenAnchor(RenderTreeBuilder renderTreeBuilder, string url)
  {
    renderTreeBuilder.OpenElement(80, "a");
    renderTreeBuilder.AddAttribute(81, "href", url);
    renderTreeBuilder.AddAttribute(82, "rel", "nofollow noopener noreferrer");
    if (url[0] == '/')
    {
      if (OnAppLinkClick.HasDelegate)
      {
        renderTreeBuilder.AddAttribute(83, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnAppLinkClick.InvokeAsync(url)));
        renderTreeBuilder.AddEventPreventDefaultAttribute(84, "onclick", true);
      }
    }
    else if (url[0] != '#' && ExternalLinksInNewTab)
    {
      renderTreeBuilder.AddAttribute(85, "target", "_blank");
    }
  }

  private static string AltText(ContainerInline containerInline)
  {
    System.Text.StringBuilder textStringBuilder = new();
    foreach (Inline inline in containerInline.Descendants<Inline>())
    {
      switch (inline)
      {
        case LiteralInline literalInline:
          textStringBuilder.Append(literalInline.Content.ToString());
          break;
        case CodeInline codeInline:
          textStringBuilder.Append(codeInline.Content);
          break;
        case HtmlEntityInline htmlEntityInline:
          textStringBuilder.Append(htmlEntityInline.Transcoded.ToString());
          break;
        default:
          break;
      }
    }

    return textStringBuilder.ToString();
  }
}
