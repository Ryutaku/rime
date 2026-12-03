local weekdays = {'日', '一', '二', '三', '四', '五', '六'}

return function(input, seg)
  if not seg:has_tag('date_time') then return end

  local now = os.time()
  local candidates
  if input == 'date' then
    local today = os.date('*t', now)
    local chinese_date = string.format('%d年%d月%d日', today.year, today.month, today.day)
    candidates = {
      os.date('%Y-%m-%d', now),
      chinese_date,
      os.date('%Y/%m/%d', now),
      chinese_date .. ' 星期' .. weekdays[today.wday],
    }
  elseif input == 'time' then
    candidates = {
      os.date('%H:%M', now),
      os.date('%H:%M:%S', now),
      os.date('%H时%M分', now),
    }
  else
    return
  end

  for _, value in ipairs(candidates) do
    yield(Candidate('date_time', seg.start, seg._end, value, ''))
  end
end
