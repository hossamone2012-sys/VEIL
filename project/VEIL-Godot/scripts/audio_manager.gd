class_name VeilAudioManager
extends Node

var buses: Dictionary[String, int] = {}
var volumes: Dictionary[String, float] = {"Master": 0.0, "Music": -6.0, "SFX": -2.0, "Ambient": -8.0}

func setup() -> void:
	for bus_name in ["Master", "Music", "SFX", "Ambient"]:
		var index: int = AudioServer.get_bus_index(bus_name)
		if index < 0:
			AudioServer.add_bus()
			index = AudioServer.get_bus_count() - 1
			AudioServer.set_bus_name(index, bus_name)
		buses[bus_name] = index
		AudioServer.set_bus_volume_db(index, volumes[bus_name])

func set_volume(bus_name: String, db: float) -> void:
	if not buses.has(bus_name): return
	volumes[bus_name] = db
	AudioServer.set_bus_volume_db(buses[bus_name], db)

func save_settings(path: String) -> void:
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file: file.store_string(JSON.stringify(volumes))

func load_settings(path: String) -> void:
	if not FileAccess.file_exists(path): return
	var file := FileAccess.open(path, FileAccess.READ)
	if not file: return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	if parsed is Dictionary:
		for key in volumes.keys():
			if parsed.has(key): set_volume(key, float(parsed[key]))
