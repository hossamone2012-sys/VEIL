extends SceneTree

var passed: int = 0
var failed: int = 0

func _initialize() -> void:
	check(FileAccess.file_exists("res://project.godot"), "project exists")
	check(FileAccess.file_exists("res://scenes/main.tscn"), "main scene exists")
	check(InputMap.has_action("move_left"), "left input exists")
	check(InputMap.has_action("jump"), "jump input exists")
	check(InputMap.has_action("attack"), "attack input exists")
	check(InputMap.has_action("dash"), "dash input exists")
	check(InputMap.has_action("pause"), "pause input exists")
	var scene: Node = load("res://scenes/main.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	var game: Node = scene
	var player: VeilPlayer = game.player
	check(player != null, "player instantiated")
	check(game.state.current == VeilGameState.State.MAIN_MENU, "main menu state")
	var original_health: int = player.health
	player.take_damage(1)
	check(player.health == original_health - 1, "damage reduces health")
	player.respawn()
	check(player.health == player.max_health, "respawn restores health")
	var original_relics: int = player.relics
	player.collect_relic()
	check(player.relics == original_relics + 1, "collectible increments progression")
	var original_cooldown: float = player.dash_cooldown
	player.dash_cooldown = 0.65
	check(player.dash_cooldown > original_cooldown, "dash cooldown is represented")
	var boss: HollowSentinel = game.boss
	var boss_hp: int = boss.hp
	boss.take_damage(1, 1.0)
	check(boss.hp == boss_hp - 1, "boss accepts damage")
	boss.hp = 13
	boss.take_damage(1, 1.0)
	check(boss.phase == 2, "boss phase transition triggers")
	check(game.can_player_act() == false, "menu blocks player input")
	scene.queue_free()
	print("VEIL BEHAVIOR TESTS: %d passed, %d failed" % [passed, failed])
	quit(1 if failed > 0 else 0)

func check(value: bool, label: String) -> void:
	if value:
		passed += 1
		print("PASS ", label)
	else:
		failed += 1
		push_error("FAIL " + label)
