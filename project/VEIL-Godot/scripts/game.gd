extends Node2D

const PLAYER_SCRIPT = preload("res://scripts/player.gd")
const ENEMY_SCRIPT = preload("res://scripts/enemy.gd")
const BOSS_SCRIPT = preload("res://scripts/boss.gd")
const STATE_SCRIPT = preload("res://scripts/game_state.gd")
const AUDIO_SCRIPT = preload("res://scripts/audio_manager.gd")
const TOUCH_SCRIPT = preload("res://scripts/touch_controls.gd")
const SHORE_TEXTURE = preload("res://assets/stage12/ruined_shore_panorama.png")
const ARCH_TEXTURE = preload("res://assets/stage12/ruined_arch.png")
const CRYSTAL_TEXTURE = preload("res://assets/stage12/crystal_cluster.png")
const ROOT_TEXTURE = preload("res://assets/stage12/root_bridge.png")
const LANTERN_TEXTURE = preload("res://assets/stage12/lantern.png")

var player: VeilPlayer
var boss: HollowSentinel
var state: VeilGameState
var audio_manager: VeilAudioManager
var touch_controls: VeilTouchControls
var relic_positions: Array[Vector2] = [Vector2(560, 430), Vector2(1480, 300), Vector2(2670, 420)]
var collected: Array[bool] = [false, false, false]
var checkpoint: Vector2 = Vector2(120, 470)
var game_over: bool = false
var victory: bool = false
var status_time: float = 0.0
var status_text: String = ""
var boss_telegraph_time: float = 0.0
var boss_telegraph_kind: int = 0
var save_path: String = "user://veil_save_v2.json"
var settings_path: String = "user://veil_settings.json"
var story_milestone: int = 0
var boss_intro_seen: bool = false

var hud: CanvasLayer
var menu_panel: Panel
var pause_panel: Panel
var settings_panel: Panel
var title_label: Label
var objective_label: Label
var health_label: Label
var relic_label: Label
var ability_label: Label
var boss_bar: ProgressBar
var dialogue: Label

func _ready() -> void:
	RenderingServer.set_default_clear_color(Color("#070b1b"))
	state = STATE_SCRIPT.new()
	add_child(state)
	audio_manager = AUDIO_SCRIPT.new()
	add_child(audio_manager)
	audio_manager.setup()
	audio_manager.load_settings(settings_path)
	_build_world()
	_build_ui()
	_load_game()
	queue_redraw()

func _build_world() -> void:
	var platforms: Array[Rect2] = [Rect2(-300, 540, 1050, 90), Rect2(820, 500, 520, 130), Rect2(1410, 440, 510, 190), Rect2(1980, 520, 920, 110), Rect2(3000, 460, 900, 170), Rect2(180, 420, 190, 22), Rect2(470, 350, 180, 22), Rect2(760, 390, 150, 22), Rect2(1030, 330, 200, 22), Rect2(1280, 250, 180, 22), Rect2(1510, 350, 190, 22), Rect2(1770, 290, 180, 22), Rect2(2080, 400, 190, 22), Rect2(2350, 320, 210, 22), Rect2(2700, 370, 180, 22), Rect2(3150, 320, 230, 22), Rect2(3470, 250, 220, 22)]
	for rect in platforms:
		var body := StaticBody2D.new()
		body.position = rect.position + rect.size * 0.5
		var shape := CollisionShape2D.new()
		var box := RectangleShape2D.new()
		box.size = rect.size
		shape.shape = box
		body.add_child(shape)
		add_child(body)
	var player_instance := PLAYER_SCRIPT.new() as VeilPlayer
	player = player_instance
	player.position = checkpoint
	player.game = self
	add_child(player)
	player.health_changed.connect(_on_player_health)
	player.defeated.connect(_on_player_defeated)
	var camera := Camera2D.new()
	camera.position_smoothing_enabled = true
	camera.position_smoothing_speed = 7.0
	camera.limit_left = -300
	camera.limit_right = 3900
	camera.limit_top = 0
	camera.limit_bottom = 650
	camera.drag_horizontal_enabled = true
	camera.drag_horizontal_offset = 0.12
	player.add_child(camera)
	_spawn_enemy("wisp", Vector2(620, 480))
	_spawn_enemy("wisp", Vector2(900, 440))
	_spawn_enemy("stalker", Vector2(1150, 270))
	_spawn_enemy("wisp", Vector2(1540, 400))
	_spawn_enemy("stalker", Vector2(1780, 240))
	_spawn_enemy("wisp", Vector2(2250, 470))
	_spawn_enemy("stalker", Vector2(2500, 270))
	_spawn_enemy("wisp", Vector2(2860, 420))
	_spawn_enemy("stalker", Vector2(3120, 260))
	boss = BOSS_SCRIPT.new() as HollowSentinel
	boss.setup(Vector2(3460, 180), self)
	add_child(boss)

func _spawn_enemy(kind: String, at: Vector2) -> void:
	var enemy := ENEMY_SCRIPT.new() as VeilEnemy
	enemy.setup(kind, at, self)
	add_child(enemy)

func _build_ui() -> void:
	hud = CanvasLayer.new()
	add_child(hud)
	title_label = _label("VEIL", Vector2(32, 24), 28, Color("#9de8ff"))
	health_label = _label("", Vector2(32, 68), 18, Color("#dcefff"))
	relic_label = _label("", Vector2(32, 96), 18, Color("#9de8ff"))
	ability_label = _label("DASH [L]   DOUBLE JUMP [SPACE]   COMBO [K]", Vector2(32, 124), 14, Color("#8aaac0"))
	objective_label = _label("", Vector2(850, 30), 16, Color("#dcefff"))
	objective_label.size = Vector2(270, 80)
	objective_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	boss_bar = ProgressBar.new()
	boss_bar.position = Vector2(385, 30)
	boss_bar.size = Vector2(380, 18)
	boss_bar.max_value = 24
	boss_bar.show_percentage = false
	boss_bar.visible = false
	hud.add_child(boss_bar)
	dialogue = _label("", Vector2(130, 500), 20, Color("#dcefff"))
	dialogue.size = Vector2(890, 105)
	dialogue.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	dialogue.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	dialogue.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_build_menu()
	touch_controls = TOUCH_SCRIPT.new()
	hud.add_child(touch_controls)
	touch_controls.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	touch_controls.setup(false)
	_update_hud()

func _label(text: String, pos: Vector2, font_size: int, color: Color) -> Label:
	var label := Label.new()
	label.text = text
	label.position = pos
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", color)
	hud.add_child(label)
	return label

func _build_menu() -> void:
	menu_panel = Panel.new()
	menu_panel.position = Vector2(365, 115)
	menu_panel.size = Vector2(420, 390)
	hud.add_child(menu_panel)
	var title := _panel_label(menu_panel, "VEIL", Vector2(0, 30), 42, Color("#9de8ff"))
	title.size = Vector2(420, 55)
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	var sub := _panel_label(menu_panel, "ECHOES OF THE LOST WORLD", Vector2(0, 82), 14, Color("#91a9c4"))
	sub.size = Vector2(420, 30)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_add_menu_button(menu_panel, "CONTINUE", Vector2(110, 140), _continue_game)
	_add_menu_button(menu_panel, "NEW GAME", Vector2(110, 188), _new_game)
	_add_menu_button(menu_panel, "SETTINGS", Vector2(110, 236), _show_settings)
	_add_menu_button(menu_panel, "CONTROLS", Vector2(110, 284), _show_controls)
	_add_menu_button(menu_panel, "CREDITS", Vector2(110, 332), _show_credits)

func _panel_label(parent: Control, text: String, pos: Vector2, size: int, color: Color) -> Label:
	var label := Label.new()
	label.text = text
	label.position = pos
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", color)
	parent.add_child(label)
	return label

func _add_menu_button(parent: Control, text: String, pos: Vector2, callback: Callable) -> void:
	var button := Button.new()
	button.text = text
	button.position = pos
	button.size = Vector2(200, 38)
	button.focus_mode = Control.FOCUS_ALL
	button.add_theme_color_override("font_color", Color("#d9f5ff"))
	button.add_theme_color_override("font_hover_color", Color("#ffffff"))
	button.add_theme_color_override("font_pressed_color", Color("#a6eaff"))
	button.add_theme_color_override("font_outline_color", Color("#10283d"))
	button.add_theme_constant_override("outline_size", 1)
	button.pressed.connect(callback)
	parent.add_child(button)

func _continue_game() -> void:
	_load_game()
	_start_game()

func _new_game() -> void:
	collected = [false, false, false]
	checkpoint = Vector2(120, 470)
	player.relics = 0
	player.health = player.max_health
	_save_game()
	_start_game()

func _start_game() -> void:
	state.set_state(VeilGameState.State.PLAYING)
	menu_panel.visible = false
	dialogue.text = "PROLOGUE — THE SEA OF ASH\nHOSSAM: The silence is wrong.\nABDO (a memory): The world was not destroyed. Someone sealed its heart.\nRecover the three Echo Shards. They are the only keys that remember the truth."
	status_time = 6.0

func _show_settings() -> void:
	menu_panel.visible = false
	settings_panel = Panel.new()
	settings_panel.position = Vector2(350, 150)
	settings_panel.size = Vector2(450, 300)
	hud.add_child(settings_panel)
	_panel_label(settings_panel, "SETTINGS", Vector2(0, 22), 28, Color("#9de8ff")).size = Vector2(450, 40)
	var info := _panel_label(settings_panel, "Audio buses are active: Master / Music / SFX / Ambient\nScreen shake: subtle and readable\nGraphics: compatibility renderer", Vector2(32, 82), 16, Color("#dcefff"))
	info.size = Vector2(390, 110)
	info.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_add_menu_button(settings_panel, "BACK", Vector2(125, 230), func(): settings_panel.queue_free(); menu_panel.visible = true)

func _show_controls() -> void:
	menu_panel.visible = false
	dialogue.text = "A / D or arrows — Move     SPACE — Jump / Wall Jump\nK / Mouse — Attack     L / Shift — Dash     P / Esc — Pause\nE — Interact / Confirm"
	status_time = 8.0
	menu_panel.visible = true

func _show_credits() -> void:
	menu_panel.visible = false
	dialogue.text = "VEIL — ECHOES OF THE LOST WORLD\nAn original game by HOSSAM KHALIL\nBuilt with Godot using original procedural visuals and native systems."
	status_time = 8.0
	menu_panel.visible = true

func _physics_process(delta: float) -> void:
	if Input.is_action_just_pressed("pause") and state.current != VeilGameState.State.MAIN_MENU and not game_over:
		_toggle_pause()
	if boss_telegraph_time > 0.0: boss_telegraph_time -= delta
	if status_time > 0.0: status_time -= delta
	if state.current == VeilGameState.State.MAIN_MENU: return
	if state.current == VeilGameState.State.PAUSED: return
	if game_over:
		if Input.is_action_just_pressed("interact"):
			game_over = false
			victory = false
			state.set_state(VeilGameState.State.PLAYING)
			player.respawn()
		return
	if status_time <= 0.0: dialogue.text = status_text if status_text != "" else ""
	for i in relic_positions.size():
		if not collected[i] and player.global_position.distance_to(relic_positions[i]) < 45.0:
			collected[i] = true
			player.collect_relic()
			status_text = ["MEMORY I — The shore remembers a promise made before the sealing.", "MEMORY II — The marsh was built to hide the path beneath the stars.", "MEMORY III — ABDO: I stayed behind so the gate would not consume you."][player.relics - 1]
			status_time = 4.2
			_save_game()
	if player.global_position.x > 300.0 and checkpoint.x < 300.0:
		checkpoint = Vector2(300, 360)
		player.spawn_point = checkpoint
		_save_game()
	if player.global_position.x > 3200.0 and player.relics < 3:
		player.global_position.x = 3160.0
		dialogue.text = "The Observatory gate is sealed. Three Echo Shards are required."
		status_time = 2.0
	if player.global_position.x > 3200.0 and player.relics >= 3 and not boss_bar.visible:
		boss_bar.visible = true
		state.set_state(VeilGameState.State.BOSS)
		boss_intro()
	_update_hud()
	queue_redraw()

func _toggle_pause() -> void:
	if state.current == VeilGameState.State.PAUSED:
		state.set_state(VeilGameState.State.PLAYING)
		if pause_panel: pause_panel.queue_free()
	else:
		state.set_state(VeilGameState.State.PAUSED)
		pause_panel = Panel.new()
		pause_panel.position = Vector2(400, 170)
		pause_panel.size = Vector2(350, 260)
		hud.add_child(pause_panel)
		_panel_label(pause_panel, "PAUSED", Vector2(0, 24), 30, Color("#9de8ff")).size = Vector2(350, 45)
		_add_menu_button(pause_panel, "RESUME", Vector2(75, 100), _toggle_pause)
		_add_menu_button(pause_panel, "RESTART CHECKPOINT", Vector2(75, 150), func(): player.respawn(); _toggle_pause())
		_add_menu_button(pause_panel, "MAIN MENU", Vector2(75, 200), func(): pause_panel.queue_free(); menu_panel.visible = true; state.set_state(VeilGameState.State.MAIN_MENU))

func can_player_act() -> bool:
	return state.is_playable() and not game_over

func can_enemy_act() -> bool:
	return state.current == VeilGameState.State.PLAYING or state.current == VeilGameState.State.BOSS

func enemy_defeated(_enemy: Node) -> void:
	status_text = "The shadow dissolves into a forgotten name."
	status_time = 2.5

func boss_intro() -> void:
	dialogue.text = "THE HOLLOW SENTINEL\nGuardian of the Observatory — It was once sworn to protect the memories. Now it mistakes every visitor for a thief."
	status_time = 4.0

func boss_telegraph(kind: int) -> void:
	boss_telegraph_kind = kind
	boss_telegraph_time = 0.6
	dialogue.text = "THE SENTINEL GATHERS POWER — " + ["RIFT IMPACT: move beyond the expanding ring.", "VOID CHARGE: avoid its horizontal rush.", "NIGHTFALL: keep moving away from the pulse.", "STARFALL: watch for the second wave."][kind]
	status_time = 0.65

func boss_attack(kind: int, origin: Vector2, boss_phase: int) -> void:
	if not player: return
	var distance: float = player.global_position.distance_to(origin)
	if kind == 0 and distance < (165.0 if boss_phase == 1 else 210.0): player.take_damage(1)
	elif kind == 1 and absf(player.global_position.y - origin.y) < 90.0 and distance < 260.0: player.take_damage(1)
	elif kind == 2 and boss_phase == 2 and distance < 300.0: player.take_damage(1)
	elif kind == 3 and boss_phase == 2 and distance < 220.0: player.take_damage(1)
	VeilVFX.burst_at(self, origin, Color("#a78bff"), 42.0)

func boss_phase_changed(new_phase: int) -> void:
	dialogue.text = "PHASE II — THE MEMORY FRACTURES\nThe Sentinel sheds its seal. Its attacks are faster; read the warning and evade."
	status_time = 4.0
	VeilVFX.burst_at(self, boss.global_position, Color("#c3a8ff"), 70.0)

func boss_defeated() -> void:
	victory = true
	game_over = true
	state.set_state(VeilGameState.State.COMPLETE)
	boss_bar.visible = false
	dialogue.text = "EPILOGUE — THE LAST MEMORY\nABDO: You found the truth.\nHOSSAM: Then the world can remember us.\nThe seal breaks. A pale dawn reaches the Lost World.\n\nVEIL — CHAPTER ONE COMPLETE\nPress E to return to the last checkpoint."
	_save_game()

func _on_player_health(value: int) -> void:
	_update_hud()
	if value <= 0: _on_player_defeated()

func _on_player_defeated() -> void:
	game_over = true
	state.set_state(VeilGameState.State.DEAD)
	dialogue.text = "THE VEIL CLOSES\nYour light fades, but the Echo Shards remain.\nPress E to return to the last checkpoint."

func _update_hud() -> void:
	if not player: return
	health_label.text = "VITALITY  " + "◆".repeat(player.health) + "◇".repeat(player.max_health - player.health)
	relic_label.text = "ECHO SHARDS  %d / 3" % player.relics
	objective_label.text = "OBJECTIVE\n%s" % ("Recover the Echo Shards" if player.relics < 3 else "Enter the Observatory")
	if is_instance_valid(boss): boss_bar.value = boss.hp

func _save_game() -> void:
	var data := {"schema": 2, "region": "ruined_shore_glass_marsh_observatory", "story_milestone": player.relics, "relics": player.relics, "collected": collected, "checkpoint": {"x": checkpoint.x, "y": checkpoint.y}, "boss_defeated": victory}
	if FileAccess.file_exists(save_path):
		var backup := FileAccess.open(save_path + ".bak", FileAccess.WRITE)
		var old := FileAccess.open(save_path, FileAccess.READ)
		if backup and old: backup.store_string(old.get_as_text())
	var file := FileAccess.open(save_path, FileAccess.WRITE)
	if file: file.store_string(JSON.stringify(data))

func _load_game() -> void:
	var path: String = save_path if FileAccess.file_exists(save_path) else save_path + ".bak"
	if not FileAccess.file_exists(path): return
	var file := FileAccess.open(path, FileAccess.READ)
	if not file: return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	if parsed is Dictionary and int(parsed.get("schema", 0)) == 2:
		player.relics = clampi(int(parsed.get("relics", 0)), 0, relic_positions.size())
		var saved: Array = parsed.get("collected", [])
		for i in mini(saved.size(), collected.size()): collected[i] = bool(saved[i])
		var saved_checkpoint: Dictionary = parsed.get("checkpoint", {})
		checkpoint = Vector2(float(saved_checkpoint.get("x", 120.0)), float(saved_checkpoint.get("y", 470.0)))
		player.spawn_point = checkpoint

func _draw() -> void:
	draw_rect(Rect2(-400, 0, 4400, 650), Color("#070b1b"), true)
	# Stage 12 atmospheric panorama and environmental landmarks.
	draw_texture_rect(SHORE_TEXTURE, Rect2(-250, -30, 4300, 690), false, Color(0.80, 0.88, 1.0, 0.82))
	draw_texture_rect(ARCH_TEXTURE, Rect2(80, 250, 430, 330), false, Color(0.75, 0.86, 1.0, 0.62))
	draw_texture_rect(ROOT_TEXTURE, Rect2(1040, 330, 900, 300), false, Color(0.72, 0.85, 1.0, 0.45))
	draw_texture_rect(CRYSTAL_TEXTURE, Rect2(2200, 300, 420, 310), false, Color(0.78, 0.90, 1.0, 0.78))
	draw_texture_rect(LANTERN_TEXTURE, Rect2(2920, 270, 190, 240), false, Color(1.0, 0.85, 0.62, 0.85))
	var t: float = Time.get_ticks_msec() / 1000.0
	for i in 30:
		var fx: float = fposmod(float(i) * 137.0 + sin(t * 0.18 + i) * 28.0, 3900.0) - 100.0
		var fy: float = 115.0 + fposmod(float(i) * 73.0 + sin(t * 0.4 + i * 0.6) * 20.0, 430.0)
		var alpha: float = 0.18 + (sin(t * 1.8 + float(i)) + 1.0) * 0.16
		draw_circle(Vector2(fx, fy), 1.2 + (i % 3) * 0.6, Color(0.45, 0.78, 1.0, alpha))
	for i in 14:
		var x: float = i * 320.0 - 300.0
		draw_colored_polygon(PackedVector2Array([Vector2(x, 530), Vector2(x + 160, 160 + (i % 3) * 35), Vector2(x + 360, 530)]), Color(0.06, 0.10 + (i % 2) * 0.025, 0.18, 1))
	for x in range(-200, 3900, 180): draw_line(Vector2(x, 540), Vector2(x + 75, 470 - (x % 70)), Color("#1b3d52"), 3.0)
	for i in relic_positions.size():
		if not collected[i]:
			var p: Vector2 = relic_positions[i]
			draw_circle(p, 26.0 + sin(Time.get_ticks_msec() / 200.0) * 4.0, Color(0.35, 0.85, 1.0, 0.10))
			draw_colored_polygon(PackedVector2Array([p + Vector2(0,-16), p + Vector2(12,0), p + Vector2(0,16), p + Vector2(-12,0)]), Color("#8ceaff"))
	if boss_telegraph_time > 0.0 and is_instance_valid(boss): draw_circle(boss.global_position, 170.0, Color(0.75, 0.35, 1.0, 0.10))
	draw_circle(Vector2(3460, 100), 80.0, Color(0.5, 0.35, 1.0, 0.08))
	draw_line(Vector2(3460, 100), Vector2(3460, 470), Color(0.65, 0.45, 1.0, 0.25), 5.0)
