# additions/changes
	- add duplicate option to chord sequence editor
	- change voice legend to use soundfont/preset
	# Multitrack recording/UI
		The idea here is to provide a means to visualize and control the track audio signals separately and to provide a display/report of analytics. This is a combination of the Git issues 23 and 24. An approach:
		1. change the play dialog to display the track audio signals and analytics.
		1. provide a means to solo/mute tracks and to adjust the volume for each track. These controls would initial from values on the track and then be modifable during the dialog
		1. Provide a button to combine all of the tracks into a single dual channel signal based on the current solo/mute and volume settings. This would be a new signal that could be used for audio playback and recording, and video recording.
		1. The analytics can be exported to a file
		
		The Play menu item would invoke this capability. The play option on the generator would simply play a generator. 

		This method will require building track signals for tracks that may not be wanted while building up a compoistion. Typically, the user will want to build up a composition with a single track and then add additional tracks. Maybe an menu option to play only soloed/unmuted tracks would be in order. This would only preset the selected track signals and analytics. 
		
		The existing time interval mechanism would work for the menu play and play soloed/unmuted tracks.
# bugs
* playanalyticswindow redo not working
* implement undoredo for changes made to analytics track properties

# analytics charts

Features
* Time line pan/zoom in analytics will have no effect on the main time line
* Changes to track pan/zoom/volume will affect those properties on the file. This way adjustments made during analytics study will affect on the composition when played.
* Polyphony shows the number of instruments active and a given time. A voice may be made up of a number of instruments. 




