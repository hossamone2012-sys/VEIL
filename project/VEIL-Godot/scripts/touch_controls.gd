class_name VeilTouchControls
extends Control

var enabled_for_desktop: bool = false
var buttons: Dictionary[String, Button] = {}

func setup(show_on_desktop: bool = false) -> void:
	enabled_for_desktop = show_on_desktop
	visible = DisplayServer.is_touchscreen_available() or show_on_desktop
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	for spec in [["left", "◀", Vector2(28, 530)], ["right", "▶", Vector2(116, 530)], ["jump", "JUMP", Vector2(900, 520)], ["attack", "✦", Vector2(1010, 500)], ["dash", "DASH", Vector2(1010, 560)]]:
		var button := Button.new()
		button.name = spec[0]
		button.text = spec[1]
		button.position = spec[2]
		button.size = Vector2(76, 60) if spec[0] != "attack" else Vector2(64, 64)
		button.modulate = Color(0.55, 0.85, 1.0, 0.58)
		button.mouse_filter = Control.MOUSE_FILTER_PASS
		button.button_down.connect(_press.bind(str(spec[0])))
		button.button_up.connect(_release.bind(str(spec[0])))
		add_child(button)
		buttons[str(spec[0])] = button

func _press(action: String) -> void:
	if action == "left": Input.action_press("move_left")
	elif action == "right": Input.action_press("move_right")
	else: Input.action_press(action)

func _release(action: String) -> void:
	if action == "left": Input.action_release("move_left")
	elif action == "right": Input.action_release("move_right")
	else: Input.action_release(action)
