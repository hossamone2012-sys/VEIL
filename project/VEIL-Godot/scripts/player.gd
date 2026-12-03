class_name VeilPlayer
extends CharacterBody2D

signal health_changed(value: int)
signal relic_changed(value: int)
signal defeated
signal attacked

const SPEED: float = 250.0
const ACCEL: float = 1700.0
const FRICTION: float = 2100.0
const JUMP_VELOCITY: float = -555.0
const GRAVITY: float = 1500.0
const FALL_GRAVITY: float = 1900.0
const MAX_FALL: float = 780.0
const COYOTE: float = 0.105
const BUFFER: float = 0.12
const DASH_SPEED: float = 720.0
const DASH_DURATION: float = 0.14
const DASH_COOLDOWN: float = 0.58
const DOUBLE_JUMP_VELOCITY: float = -500.0
const COMBO_WINDOW: float = 0.42

var health: int = 5
var max_health: int = 5
var relics: int = 0
var facing: float = 1.0
var coyote_time: float = 0.0
var jump_buffer: float = 0.0
var dash_time: float = 0.0
var dash_cooldown: float = 0.0
var attack_time: float = 0.0
var invuln: float = 0.0
var attack_hit: bool = false
var spawn_point: Vector2
var game: Node
var attack_area: Area2D
var animation_player: AnimationPlayer
var wall_jump_lock: float = 0.0
var jumps_used: int = 0
var combo_step: int = 0
var combo_window: float = 0.0
var landing_time: float = 0.0
var anim_time: float = 0.0
var was_on_floor: bool = false
var dash_direction: float = 1.0
var hit_shake_time: float = 0.0
var camera_ref: Camera2D

func _ready() -> void:
	add_to_group("player")
	spawn_point = global_position
	collision_layer = 1
	collision_mask = 1
	var body_shape := CollisionShape2D.new()
	var capsule := CapsuleShape2D.new()
	capsule.radius = 12.0
	capsule.height = 32.0
	body_shape.shape = capsule
	add_child(body_shape)
	attack_area = Area2D.new()
	attack_area.name = "AttackHitbox"
	attack_area.collision_layer = 0
	attack_area.collision_mask = 4
	var attack_shape := CollisionShape2D.new()
	var attack_box := RectangleShape2D.new()
	attack_box.size = Vector2(78, 46)
	attack_shape.shape = attack_box
	attack_area.add_child(attack_shape)
	attack_area.position = Vector2(38, 0)
	add_child(attack_area)
	animation_player = AnimationPlayer.new()
	animation_player.name = "AnimationPlayer"
	var library := AnimationLibrary.new()
	var idle := Animation.new()
	idle.length = 1.2
	idle.loop_mode = Animation.LOOP_LINEAR
	idle.add_track(Animation.TYPE_VALUE)
	idle.track_set_path(0, NodePath(".:scale"))
	idle.track_insert_key(0, 0.0, Vector2.ONE)
	idle.track_insert_key(0, 0.6, Vector2(1.02, 0.97))
	idle.track_insert_key(0, 1.2, Vector2.ONE)
	library.add_animation(&"idle", idle)
	animation_player.add_animation_library(&"base", library)
	add_child(animation_player)
	animation_player.play(&"base/idle")
	camera_ref = get_node_or_null("Camera2D") as Camera2D
	queue_redraw()

func _physics_process(delta: float) -> void:
	if camera_ref == null: camera_ref = get_node_or_null("Camera2D") as Camera2D
	if game and not game.can_player_act(): return
	if invuln > 0.0: invuln -= delta
	if hit_shake_time > 0.0:
		hit_shake_time -= delta
		if camera_ref: camera_ref.offset = Vector2(randf_range(-3.5, 3.5), randf_range(-2.5, 2.5)) * (hit_shake_time / 0.12)
	elif camera_ref: camera_ref.offset = Vector2.ZERO
	if dash_cooldown > 0.0: dash_cooldown -= delta
	if wall_jump_lock > 0.0: wall_jump_lock -= delta
	if combo_window > 0.0: combo_window -= delta
	anim_time += delta
	if attack_time > 0.0:
		attack_time -= delta
		if not attack_hit and attack_time < 0.16:
			attack_hit = true
			deal_attack_damage()
	if dash_time > 0.0:
		dash_time -= delta
		velocity = Vector2(dash_direction * DASH_SPEED, 0.0)
		move_and_slide()
		if game: VeilVFX.burst_at(game, global_position - Vector2(facing * 20.0, 0), Color("#72e7ff"), 12.0)
		queue_redraw()
		return
	if is_on_floor():
		coyote_time = COYOTE
		jumps_used = 0
		if not was_on_floor: landing_time = 0.14
	else: coyote_time -= delta
	landing_time = maxf(landing_time - delta, 0.0)
	was_on_floor = is_on_floor()
	if Input.is_action_just_pressed("jump"): jump_buffer = BUFFER
	else: jump_buffer -= delta
	var axis: float = Input.get_axis("move_left", "move_right")
	if wall_jump_lock <= 0.0 and axis != 0.0:
		facing = sign(axis)
		velocity.x = move_toward(velocity.x, axis * SPEED, ACCEL * delta)
	else:
		velocity.x = move_toward(velocity.x, 0.0, FRICTION * delta)
	if jump_buffer > 0.0 and (coyote_time > 0.0 or is_on_floor()):
		velocity.y = JUMP_VELOCITY
		jumps_used = 1
		jump_buffer = 0.0
		coyote_time = 0.0
	elif jump_buffer > 0.0 and is_on_wall() and not is_on_floor():
		velocity = Vector2(-get_wall_normal().x * SPEED * 1.12, JUMP_VELOCITY * 0.92)
		facing = sign(velocity.x)
		wall_jump_lock = 0.18
		jumps_used = 1
		jump_buffer = 0.0
	elif jump_buffer > 0.0 and jumps_used == 1 and not is_on_floor():
		velocity.y = DOUBLE_JUMP_VELOCITY
		velocity.x = facing * SPEED * 1.08
		jumps_used = 2
		jump_buffer = 0.0
		if game: VeilVFX.burst_at(game, global_position, Color("#a8f3ff"), 18.0)
	if not Input.is_action_pressed("jump") and velocity.y < -180.0: velocity.y = -180.0
	if not is_on_floor():
		velocity.y += (FALL_GRAVITY if velocity.y > 0.0 else GRAVITY) * delta
		velocity.y = minf(velocity.y, MAX_FALL)
	if Input.is_action_just_pressed("dash") and dash_cooldown <= 0.0:
		dash_time = DASH_DURATION
		dash_cooldown = DASH_COOLDOWN
		dash_direction = facing
		invuln = 0.22
		velocity.y = 0.0
	if Input.is_action_just_pressed("attack") and attack_time <= 0.0:
		combo_step = 2 if combo_window > 0.0 and combo_step == 1 else 1
		attack_time = 0.32 if combo_step == 2 else 0.26
		combo_window = COMBO_WINDOW
		attack_hit = false
		attacked.emit()
	move_and_slide()
	if global_position.y > 900.0: respawn()
	queue_redraw()

func deal_attack_damage() -> void:
	attack_area.position.x = facing * 38.0
	for enemy in attack_area.get_overlapping_bodies():
		if is_instance_valid(enemy) and enemy.has_method("take_damage"):
			enemy.take_damage(1, facing)
			if game: VeilVFX.burst_at(game, enemy.global_position, Color("#d3fbff"), 20.0)
	if game: VeilVFX.burst_at(game, global_position + Vector2(facing * 35.0, -3), Color("#8ceaff"), 16.0)

func take_damage(amount: int) -> void:
	if invuln > 0.0: return
	health = maxi(health - amount, 0)
	invuln = 0.75
	hit_shake_time = 0.12
	velocity.y = -280.0
	health_changed.emit(health)
	if health <= 0: defeated.emit()
	queue_redraw()

func collect_relic() -> void:
	relics += 1
	relic_changed.emit(relics)
	if game: VeilVFX.burst_at(game, global_position, Color("#a8f3ff"), 34.0)

func respawn() -> void:
	global_position = spawn_point
	velocity = Vector2.ZERO
	health = max_health
	invuln = 1.0
	health_changed.emit(health)

func _draw() -> void:
	var glow: Color = Color(0.30, 0.88, 1.0, 0.18)
	draw_circle(Vector2(0, 4), 34.0, glow)
	var body: Color = Color(0.12, 0.25, 0.38) if invuln <= 0.0 or int(invuln * 20.0) % 2 == 0 else Color(0.8, 0.9, 1.0)
	# Layered cloak silhouette, mask, scarf and luminous edge accents.
	draw_colored_polygon(PackedVector2Array([Vector2(-12,-7), Vector2(-18,8), Vector2(-14,23), Vector2(-4,17), Vector2(2,24), Vector2(13,16), Vector2(18,5), Vector2(10,-7)]), Color(body.r * 0.58, body.g * 0.62, body.b * 0.72, 0.98))
	draw_colored_polygon(PackedVector2Array([Vector2(-9,5), Vector2(-15,17), Vector2(-9,15), Vector2(-3,23), Vector2(2,16), Vector2(9,20), Vector2(13,7)]), Color(0.12,0.24,0.36,0.95))
	draw_circle(Vector2(0, -5), 11.0, Color(0.035, 0.07, 0.13))
	draw_colored_polygon(PackedVector2Array([Vector2(-9,-12), Vector2(-6,-20), Vector2(-1,-24), Vector2(4,-23), Vector2(11,-12), Vector2(7,-4), Vector2(-7,-4)]), Color(0.70,0.82,0.92))
	draw_line(Vector2(-7, -8), Vector2(7, -8), Color(0.08,0.17,0.28), 3.0)
	draw_line(Vector2(facing * 4, -7), Vector2(facing * 9, -7), Color(0.15, 0.85, 1.0), 3.0)
	draw_line(Vector2(-11, 3), Vector2(9, 3), Color(0.25, 0.85, 1.0, 0.55), 2.0)
	draw_line(Vector2(facing * 12, 4), Vector2(facing * 25, -1), Color(0.20, 0.55, 0.82), 3.0)
	draw_line(Vector2(facing * 22, -1), Vector2(facing * 34, -12), Color(0.72, 0.95, 1.0), 2.0)
	var bob: float = sin(anim_time * 8.0) * 1.5 if is_on_floor() and absf(velocity.x) < 12.0 else 0.0
	draw_circle(Vector2(0, 18 + bob), 7.0 + absf(velocity.x) * 0.012, Color(0.04, 0.08, 0.14, 0.24))
	if landing_time > 0.0:
		var land_alpha: float = landing_time / 0.14
		draw_arc(Vector2(0, 17), 18.0 + (1.0 - land_alpha) * 12.0, 0.0, TAU, 24, Color(0.5, 0.85, 1.0, land_alpha * 0.55), 2.0)
	if attack_time > 0.0:
		draw_arc(Vector2(facing * 20.0, 0), 35.0, -1.0 if facing > 0 else 2.1, 1.0 if facing > 0 else 4.1, 24, Color(0.55, 0.95, 1.0, 0.8), 5.0)
		draw_arc(Vector2(facing * 20.0, 0), 44.0, -1.15 if facing > 0 else 2.0, 1.15 if facing > 0 else 4.25, 18, Color(0.20, 0.62, 1.0, 0.30), 2.0)
		if combo_step == 2: draw_arc(Vector2(facing * 20.0, 0), 52.0, -1.35 if facing > 0 else 1.85, 1.35 if facing > 0 else 4.45, 22, Color(0.75, 0.98, 1.0, 0.65), 3.5)
