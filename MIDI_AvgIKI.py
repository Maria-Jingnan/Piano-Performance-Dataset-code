import matplotlib as mpl
from pathlib import Path
import re
import numpy as np
import pandas as pd
import matplotlib.pyplot as plt
import seaborn as sns
import matplotlib.ticker as mticker

mpl.rcParams.update({
    "font.family": "cmr10",
    "font.serif": ["Computer Modern Roman"],
    "axes.unicode_minus": False,  
    "axes.formatter.use_mathtext": True, 
})

BIDS_ROOT = Path()
participants_path = Path()
musical_experience_path =Path() 

df_participants = pd.read_csv(
	participants_path,
	sep="\t"
)

df_exp = pd.read_csv(
	musical_experience_path,
	sep="\t"
)

df_exp = df_exp.merge(
	df_participants[["participant_id", "age"]],
	on="participant_id",
	how="left"
)

df_exp["Experience_years"] = (
	df_exp["age"] - df_exp["start_age"]
)

df_exp["Practice_Hours"] = (
	df_exp["avg_practice_hours"]
	* 52
	* df_exp["Experience_years"]
)

practice_hours = df_exp[
	["participant_id", "Practice_Hours"]
]



results = []
raw_points = []

total_original_count = 0
total_removed_points = 0
total_filtered_count = 0


# Calculate IKI for each participant and task


for events_file in sorted(BIDS_ROOT.rglob("*_events.tsv")):

	# Only process events files inside a motion directory
	if "motion" not in [part.lower() for part in events_file.parts]:
		continue

	match = re.match(
		r"(sub-[^_]+)_task-(.+?)_events$",
		events_file.stem
	)

	if match is None:
		continue

	participant_id = match.group(1)
	task = match.group(2)

	print(f"Processing {participant_id}, task {task}")

	events = pd.read_csv(events_file, sep="\t")

	# Check required columns
	if not {"onset", "duration"}.issubset(events.columns):
		print(f"Skipping: missing onset or duration in {events_file}")
		continue

	events["onset"] = pd.to_numeric(
		events["onset"], errors="coerce"
	)

	events["duration"] = pd.to_numeric(
		events["duration"], errors="coerce"
	)

	events = events.dropna(
		subset=["onset", "duration"]
	)

	# Sort BIDS events by onset time
	events = events.sort_values(
		"onset"
	).reset_index(drop=True)

	
	# Construct chronological note-on and note-off events

	note_events = []

	for _, row in events.iterrows():

		note_onset = row["onset"]
		note_off = row["onset"] + row["duration"]

		note_events.append(
			(note_onset, "on")
		)

		note_events.append(
			(note_off, "off")
		)

	# Sort all events chronologically.
	# At identical timestamps, note-off is processed before note-on,
	# matching the alphabetical ordering of the original event tuples.
	note_events = sorted(
		note_events,
		key=lambda x: (x[0], x[1])
	)

	# Calculate IKI

	inter_key_intervals = []
	last_note_off_time = None

	for timestamp, event_type in note_events:

		if event_type == "off":

			last_note_off_time = timestamp

		elif event_type == "on" and last_note_off_time is not None:

			inter_key_interval = (
				timestamp - last_note_off_time
			)

			inter_key_intervals.append(
				inter_key_interval
			)

			last_note_off_time = None

	inter_key_intervals = np.array(
		inter_key_intervals,
		dtype=float
	)

	
	# Z-score filtering (threshold = 4)
	

	original_count = len(inter_key_intervals)

	if original_count == 0:
		print(f"No IKI values for {participant_id}, {task}")
		continue

	std_original = np.std(inter_key_intervals)

	if std_original > 0:

		z_scores = (
			inter_key_intervals - np.mean(inter_key_intervals)
		) / std_original

		keep_mask = np.abs(z_scores) <= 4

	else:

		keep_mask = np.ones(
			original_count,
			dtype=bool
		)

	filtered_intervals = inter_key_intervals[keep_mask]

	filtered_count = len(filtered_intervals)
	removed_points = original_count - filtered_count

	total_original_count += original_count
	total_removed_points += removed_points
	total_filtered_count += filtered_count

	if filtered_count == 0:
		print(f"All IKI values removed for {participant_id}, {task}")
		continue

	
	# Calculate mean and SD


	avg_iki = np.mean(filtered_intervals)
	std_iki = np.std(filtered_intervals)

	results.append({
		"participant_id": participant_id,
		"task": task,
		"Mean_IKI": avg_iki,
		"SD_IKI": std_iki,
		"Original_Count": original_count,
		"Filtered_Count": filtered_count,
		"Removed_Count": removed_points
	})

	# Store filtered raw data points
	for value in filtered_intervals:

		raw_points.append({
			"participant_id": participant_id,
			"task": task,
			"IKI": value
		})

	print(
		f"{participant_id} | {task} | "
		f"Original: {original_count} | "
		f"Removed: {removed_points} | "
		f"Retained: {filtered_count} | "
		f"Mean IKI: {avg_iki:.4f} | "
		f"SD: {std_iki:.4f}"
	)






if len(results) == 0:
	raise ValueError("No valid IKI results were generated.")

results_df = pd.DataFrame(results)
raw_points_df = pd.DataFrame(raw_points)


results_df = results_df.merge(
	practice_hours,
	on="participant_id",
	how="left"
)

raw_points_df = raw_points_df.merge(
	practice_hours,
	on="participant_id",
	how="left"
)

# Plot

sns.set_style("white")

for task in sorted(results_df["task"].unique()):

	task_results = results_df[
		results_df["task"] == task
	].copy()

	task_raw = raw_points_df[
		raw_points_df["task"] == task
	].copy()

	# Sort participants by ascending practice hours
	task_results = task_results.sort_values(
		"Practice_Hours"
	)

	participant_order = task_results[
		"participant_id"
	].tolist()

	task_raw["participant_id"] = pd.Categorical(
		task_raw["participant_id"],
		categories=participant_order,
		ordered=True
	)

	task_raw = task_raw.sort_values(
		"participant_id"
	)

	x_positions = np.arange(len(task_results))

	fig, ax = plt.subplots(figsize=(20, 12))

	# Mean IKI bars
	ax.bar(
		x_positions,
		task_results["Mean_IKI"],
		color="grey",
		edgecolor="none",
		width=0.8,
		zorder=1
	)

	# Raw filtered individual IKI values
	for i, participant in enumerate(participant_order):

		participant_data = task_raw[
			task_raw["participant_id"] == participant
		]

		jitter = np.random.uniform(
			-0.125,
			0.125,
			size=len(participant_data)
		)

		ax.scatter(
			x_positions[i] + jitter,
			participant_data["IKI"],
			color="green",
			s=16,
			alpha=0.3,
			zorder=3
		)

	# Add standard deviation error bars
	for i, bar in enumerate(ax.patches):

		height = bar.get_height()
		std = task_results["SD_IKI"].iloc[i]

		if pd.notna(std):
			ax.errorbar(
				x_positions[i],
				height,
				yerr=std,
				fmt="none",
				ecolor="black",
				elinewidth=1.5,
				capsize=5,
				capthick=1.5,
				zorder=5
			)

	# Formatting
	ax.set_xlabel(
		"Participant",
		fontsize=60,
		labelpad=40
	)

	ax.set_ylabel(
		"Average Inter-Key Interval(s)",
		fontsize=60,
		labelpad=40
	)

	ax.set_ylim(-0.1, 4.0)
	ax.set_yticks([i * 0.5 for i in range(9)])

	ax.set_xticks(x_positions)
	ax.set_xticklabels(
		participant_order,
		rotation=90,
		fontsize=55
	)

	ax.tick_params(axis="y", labelsize=55)

	ax.yaxis.set_major_formatter(
		mticker.FormatStrFormatter("%.1f")
	)

	ax.set_title(task, fontsize=60, pad=30)

	plt.tight_layout()

	plt.show()
