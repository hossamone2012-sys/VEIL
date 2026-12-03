extends SceneTree
func _initialize() -> void:
	var resource: Resource = load("res://scripts/enemy.gd")
	print("loaded=", resource != null)
	quit(0 if resource else 1)
