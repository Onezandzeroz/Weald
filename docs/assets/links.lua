-- Pandoc Lua filter: print the address after an external link.
-- A PDF has no hover, so a source list without visible URLs is useless on paper.
-- Links whose visible text already is the address are left alone.

function Link(el)
  local target = el.target
  if not target:match('^https?://') then
    return nil
  end
  local text = pandoc.utils.stringify(el.content)
  local bare = target:gsub('^https?://', ''):gsub('/$', '')
  if text == target or text == bare or text:find(bare, 1, true) then
    return nil
  end
  return {
    el,
    pandoc.Space(),
    pandoc.Span({ pandoc.Str('(' .. target .. ')') }, { class = 'url' })
  }
end
