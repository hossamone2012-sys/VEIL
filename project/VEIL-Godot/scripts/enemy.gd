class_name VeilEnemy
extends CharacterBody2D

signal state_changed(state: String)

enum State { IDLE, PATROL, DETECT, CHASE, ATTACK, HURT, DEAD }
var kind: String = "wisp"
var hp: int = 2
var max_hp: int = 2
var speed: float = 70.0
var phase: float = 0.0
var state: State = State.PATROL
var state_time: float = 0.0
var attack_cooldown: float = 0.0
var home_x: float = 0.0
var game: Node
var visual_time: float = 0.0
var flash_time: float = 0.0

func setup(enemy_kind: String, anchor: Vector2, world: Node) -> void:
	kind = enemy_kind
	global_position = anchor
	home_x = anchor.x
	game = world
	max_hp = 3 if kind == "stalker" else 2
	hp = max_hp
	speed = 52.0 if kind == "stalker" else 74.0
	collision_layer = 4
	collision_mask = 1
	add_to_group("enemies")
	var shape := CollisionShape2D.new()
	var circle := CircleShape2D.new()
	circle.radius = 16.0
	shape.shape = circle
	add_child(shape)
	queue_redraw()

func set_state(next: State) -> void:
	if state == next: return
	state = next
	state_time = 0.0
	state_changed.emit(State.keys()[state])

func _physics_process(delta: float) -> void:
	phase += delta
	visual_time += delta
	state_time += delta
	flash_time = maxf(flash_time - delta, 0.0)
	attack_cooldown = maxf(attack_cooldown - delta, 0.0)
	var player := get_tree().get_first_node_in_group("player") as VeilPlayer
	if not player or game and not game.can_enemy_act(): return
	var distance: float = global_position.distance_to(player.global_position)
	if state == State.PATROL and distance < 330.0: set_state(State.DETECT)
	match state:
		State.PATROL:
			velocity.x = move_toward(velocity.x, sin(phase * 0.8) * speed, 300.0 * delta)
			if absf(global_position.x - home_x) > 150.0: set_state(State.IDLE)
		State.IDLE:
			velocity.x = move_toward(velocity.x, 0.0, 500.0 * delta)
			if state_time > 1.2: set_state(State.PATROL)
		State.DETECT:
			velocity.x = move_toward(velocity.x, 0.0, 800.0 * delta)
			if state_time > 0.35: set_state(State.CHASE)
		State.CHASE:
			var direction: float = sign(player.global_position.x - global_position.x)
			velocity.x = move_toward(velocity.x, direction * speed, 380.0 * delta)
			if distance < 46.0 and attack_cooldown <= 0.0: set_state(State.ATTACK)
			elif distance > 520.0: set_state(State.PATROL)
		State.ATTACK:
			velocity.x = move_toward(velocity.x, 0.0, 700.0 * delta)
			if state_time > 0.18 and state_time < 0.30 and distance < 58.0: player.take_damage(1)
			if state_time > 0.55:
				attack_cooldown = 1.15 if kind == "stalker" else 0.9
				set_state(State.CHASE)
		State.HURT:
			velocity.x = move_toward(velocity.x, 0.0, 600.0 * delta)
			if state_time > 0.18: set_state(State.CHASE)
	if kind == "stalker":
		velocity.y = minf(velocity.y + 1500.0 * delta, 780.0)
	else:
		velocity.y = sin(visual_time * 2.8) * 24.0
	move_and_slide()
	queue_redraw()

func take_damage(amount: int, push: float) -> void:
	if state == State.DEAD: return
	hp -= amount
	velocity.x = push * 250.0
	velocity.y = -210.0
	flash_time = 0.16
	if hp <= 0:
		set_state(State.DEAD)
		if game: game.enemy_defeated(self)
		if game: VeilVFX.burst_at(game, global_position, Color("#bdeeff"), 28.0)
		queue_free()
	else:
		set_state(State.HURT)
	queue_redraw()

func _draw() -> void:
	var c: Color = Color(0.56, 0.27, 0.78) if kind == "wisp" else Color(0.86, 0.29, 0.32)
	var pulse: float = 1.0 + sin(phase * (7.0 if kind == "wisp" else 4.0)) * 0.08
	var hover: float = sin(visual_time * 3.2) * 3.0 if kind == "wisp" else sin(visual_time * 8.0) * 1.5
	var body_color: Color = Color(1.0, 0.85, 0.55) if flash_time > 0.0 else c
	draw_circle(Vector2(0, hover), 22.0 * pulse, Color(body_color, 0.12))
	draw_circle(Vector2(0, hover), 14.0 * pulse, body_color)
	draw_colored_polygon(PackedVector2Array([Vector2(-12,-2+hover),Vector2(-8,-14+hover),Vector2(-2,-9+hover),Vector2(0,-17+hover),Vector2(7,-10+hover),Vector2(12,-2+hover),Vector2(8,9+hover),Vector2(0,14+hover),Vector2(-8,9+hover)]), body_color.darkened(0.28))
	draw_circle(Vector2(-5, -4 + hover), 3.5, Color(0.35, 0.90, 1.0))
	draw_circle(Vector2(5, -4 + hover), 3.5, Color(0.35, 0.90, 1.0))
	draw_line(Vector2(-9, 9), Vector2(-2, 15), c.lightened(0.25), 2.0)
	draw_line(Vector2(2, 15), Vector2(9, 9), c.lightened(0.25), 2.0)
