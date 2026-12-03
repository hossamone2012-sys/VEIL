class_name HollowSentinel
extends CharacterBody2D

signal phase_changed(phase: int)
enum State { INTRO, IDLE, TELEGRAPH, ATTACK, RECOVERY, STAGGER, DEAD }
var hp: int = 24
var max_hp: int = 24
var phase: int = 1
var state: State = State.INTRO
var state_time: float = 0.0
var attack_cooldown: float = 1.4
var game: Node
var hurt_flash: float = 0.0
var attack_kind: int = 0
var defeated_once: bool = false

func setup(anchor: Vector2, world: Node) -> void:
	global_position = anchor
	game = world
	collision_layer = 4
	collision_mask = 1
	add_to_group("enemies")
	var shape := CollisionShape2D.new()
	var capsule := CapsuleShape2D.new()
	capsule.radius = 28.0
	capsule.height = 78.0
	shape.shape = capsule
	add_child(shape)
	queue_redraw()

func _physics_process(delta: float) -> void:
	state_time += delta
	if hurt_flash > 0.0: hurt_flash -= delta
	if state == State.DEAD or not game or not game.can_enemy_act(): return
	var player := get_tree().get_first_node_in_group("player") as VeilPlayer
	if not player: return
	attack_cooldown = maxf(attack_cooldown - delta, 0.0)
	match state:
		State.INTRO:
			velocity.x = move_toward(velocity.x, 0.0, 500.0 * delta)
			if state_time > 1.4:
				state = State.IDLE
				game.boss_intro()
		State.IDLE:
			var dir: float = sign(player.global_position.x - global_position.x)
			velocity.x = move_toward(velocity.x, dir * (55.0 if phase == 1 else 82.0), 280.0 * delta)
			if attack_cooldown <= 0.0: _begin_attack()
		State.TELEGRAPH:
			velocity.x = move_toward(velocity.x, 0.0, 900.0 * delta)
			if state_time > (0.55 if phase == 1 else 0.4):
				state = State.ATTACK
				state_time = 0.0
		State.ATTACK:
			velocity.x = move_toward(velocity.x, 0.0, 1000.0 * delta)
			if state_time < 0.10: game.boss_attack(attack_kind, global_position, phase)
			if state_time > 0.24:
				state = State.RECOVERY
				state_time = 0.0
				attack_cooldown = 1.35 if phase == 1 else 0.95
		State.RECOVERY:
			if state_time > (0.72 if phase == 1 else 0.5): state = State.IDLE
		State.STAGGER:
			velocity.x = move_toward(velocity.x, 0.0, 1000.0 * delta)
			if state_time > 0.35: state = State.IDLE
	move_and_slide()
	queue_redraw()

func _begin_attack() -> void:
	state = State.TELEGRAPH
	state_time = 0.0
	attack_kind = (attack_kind + 1) % (2 if phase == 1 else 4)
	if game: game.boss_telegraph(attack_kind)

func take_damage(amount: int, push: float) -> void:
	if state == State.DEAD: return
	hp -= amount
	hurt_flash = 0.15
	velocity.x = push * 180.0
	state = State.STAGGER
	state_time = 0.0
	if hp <= max_hp / 2 and phase == 1:
		phase = 2
		phase_changed.emit(phase)
		if game: game.boss_phase_changed(phase)
	if hp <= 0 and not defeated_once:
		defeated_once = true
		state = State.DEAD
		if game: game.boss_defeated()
		queue_free()
	queue_redraw()

func _draw() -> void:
	var col: Color = Color(1.0, 0.75, 0.38) if hurt_flash > 0.0 else (Color("#7e62c7") if phase == 2 else Color("#304b66"))
	var telegraph: float = 0.0
	if state == State.TELEGRAPH: telegraph = 1.0 + sin(state_time * 18.0) * 0.35
	var hover: float = sin(Time.get_ticks_msec() / 280.0) * 3.0
	draw_circle(Vector2.ZERO, 86.0 * telegraph, Color(0.32, 0.22, 0.52, 0.12 if state != State.TELEGRAPH else 0.30))
	draw_circle(Vector2(0, -15 + hover), 30.0, col)
	draw_rect(Rect2(-30, hover, 60, 55), col, true)
	draw_circle(Vector2(-10, -18 + hover), 5.0 + (0.8 if state == State.TELEGRAPH else 0.0), Color(0.93, 0.95, 1.0))
	draw_circle(Vector2(10, -18 + hover), 5.0 + (0.8 if state == State.TELEGRAPH else 0.0), Color(0.93, 0.95, 1.0))
	draw_line(Vector2(-25, 39 + hover), Vector2(-44, 67 + hover), col.lightened(0.15), 8.0)
	draw_line(Vector2(25, 39 + hover), Vector2(44, 67 + hover), col.lightened(0.15), 8.0)
	if state == State.TELEGRAPH:
		draw_arc(Vector2.ZERO, 105.0 * telegraph, 0.0, TAU, 48, Color(0.8, 0.5, 1.0, 0.75), 3.0)
