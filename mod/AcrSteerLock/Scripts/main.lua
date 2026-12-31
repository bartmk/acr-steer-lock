-- AcrSteerLock: tells the SimHub plugin how far the steering of the car you drive turns. Only reads game data.
-- Writes %LOCALAPPDATA%\AcrSteerLock\state.txt, one line: "car|<asset>|<name>|<degrees to one side>|end" or "none|end".
local FILE = (os.getenv("LOCALAPPDATA") or "") .. "\\AcrSteerLock\\state.txt"
local player, retry, last, failed = nil, 0, nil, false

local function log(fmt, ...) print(string.format("[AcrSteerLock] " .. fmt .. "\n", ...)) end

local function write(line)
    if line == last then return end
    local f, e = io.open(FILE, "w")
    if not f then
        if not failed then failed = true; log("can't write %s: %s", FILE, tostring(e)) end
        return
    end
    f:write(line); f:close()
    last, failed = line, false
    log("%s", line)
end

local function car_line()
    -- the game's own player lives as long as the game: searched for once, not on every look
    if not (player and player:IsValid()) then
        player = nil
        if retry > 0 then retry = retry - 1; return nil end
        retry = 5
        local p = FindFirstOf("LocalPlayer")
        if not (p and p:IsValid()) then return nil end
        player = p
    end
    local pc = player.PlayerController
    if not pc:IsValid() then return nil end
    local pawn = pc.Pawn
    if not pawn:IsValid() then return nil end
    local data = pawn.p_car_data                -- (not there on a film's camera: the pcall below ends it)
    if not data:IsValid() then return nil end
    local half = tonumber(data.SteerData.SteerLock)
    if not half or half < 45 or half > 1260 then return nil end
    local asset = data:GetFName():ToString()
    local ok, name = pcall(function() return data.ScreenName:ToString() end)
    name = (ok and name ~= "" and name or asset):gsub("[|\r\n]", " ")
    return string.format("car|%s|%s|%.2f|end", asset, name, half)
end

write("none|end")
LoopInGameThreadWithDelay(1000, function()
    local ok, line = pcall(car_line)
    write(ok and line or "none|end")
end)
