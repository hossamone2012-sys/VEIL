class_name VeilVFX
extends Node2D

var life: float = 0.35
var tint: Color = Color.WHITE
var radius: float = 8.0
var burst: bool = true

static func burst_at(parent: Node, at: Vector2, color: Color, size: float = 18.0) -> void:
	var fx := VeilVFX.new()
	fx.global_position = at
	fx.tint = color
	fx.radius = size
	parent.add_child(fx)

func _process(delta: float) -> void:
	life -= delta
	radius += 95.0 * delta
	queue_redraw()
	if life <= 0.0: queue_free()

func _draw() -> void:
	var alpha: float = clampf(life / 0.35, 0.0, 1.0)
	for i in 8:
		var angle: float = float(i) * TAU / 8.0
		var end := Vector2(cos(angle), sin(angle)) * radius
		draw_line(Vector2.ZERO, end, Color(tint, alpha), 2.0)
	draw_circle(Vector2.ZERO, radius * 0.18, Color(tint, alpha * 0.8))
