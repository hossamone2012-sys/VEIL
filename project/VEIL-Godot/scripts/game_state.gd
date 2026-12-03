class_name VeilGameState
extends Node

signal state_changed(previous: String, current: String)

enum State { MAIN_MENU, PLAYING, DIALOGUE, PAUSED, BOSS, DEAD, COMPLETE }
var current: State = State.MAIN_MENU

func set_state(next: State) -> void:
	if current == next: return
	var previous_name: String = State.keys()[current]
	var next_name: String = State.keys()[next]
	current = next
	state_changed.emit(previous_name, next_name)

func is_playable() -> bool:
	return current == State.PLAYING or current == State.BOSS
