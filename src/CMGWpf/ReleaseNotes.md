# Version 4.1.0
	Changed duration of last note in an algorithmic generator to full length rather than truncating at the stop time. 
	Fixed handling of voice volume and velocity in stochastic generator
	Corrected DSP when decay time is short and when note interval is less than a specified duration
	Corrected loading and playing of compositions with sequencer algorithms
	Moved stochastic parameter 'events/sec' for the dynamic parameters to the voices. Each voice can now have a different cloud density.
	Improved and corrected the Ensemble Voice and Note Sequencer Edit UIs
	Implemented time snapping for generators
	Removed dead signal from audio signal leaving up to 1 second of silence at the end of a composition
	Cleaned up the user settings file to remove unused parameters
# Version 4.2.0
	Implemented preset review dialog for the user to review the presets with DSP parameter settings.
	Tuned up the DSP.
# Version 5.0 
	Added Chord sequencer generator
	Modified the Voice Legend in the Play Dialog to show soundfont and preset names
	Fixed video recording positioning problem
	Fixed play dialog current position initialization. 
# Version 5.0.1
	Partially implemented voice editing in stochastic generator
	Added voice legend option to video recording
	Repaired editing bug in Chord Sequencer
	Refactored Ensemble Voices
	Added Soundfont loading error checks
# Version 5.0.3
	Changed volume and pan algorithms to be applied to the sample at the time of generation rather than at the time of playback in algorithmic and chordsequencer generators. This allows for more accurate volume and pan control when using the chord sequencer generator.
	Added glissando to algorithmic generator
	Fixed load XML bug in stochastic class
	Added soft recovery from bad soundfont file load
	Adjusted placement of buttons in the stochastic generator edit dialog
	Changed play dialog voice legend to include voices for stochastic generators
	Adjusted stochastic composition algorithm
	Added duplicate option to chord sequence editor
	Changed voice legend to use soundfont/preset
	Chord sequencer generator highlighting poor. Changed HSL mapping when selected.
# Version 5.1.0
	Added undo/redo to all CMG file editing dialogs
	Added audio analytics capability
	Adjusted button sizes
	Fixed some XML loading errors
