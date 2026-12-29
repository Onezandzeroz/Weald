-- Pandoc Lua filter: turn ```mermaid code blocks into <pre class="mermaid">
-- containers that the Mermaid script in template.html renders as SVG
-- before the page is printed to PDF.

function CodeBlock(el)
  if el.classes:includes('mermaid') then
    local s = el.text
    s = s:gsub('&', '&amp;')
    s = s:gsub('<', '&lt;')
    s = s:gsub('>', '&gt;')
    return pandoc.RawBlock('html', '<pre class="mermaid">' .. s .. '</pre>')
  end
end
