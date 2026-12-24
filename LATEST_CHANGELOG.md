## v2.2.0 (minor)

Changes since v2.1.0:

- Build the non-ANSI test console without Spectre's CI enrichers (Claude)
- Reserve a border's frame apart from its Padding [minor] (Claude)
- Leave cursor positions 0-based on a console without ANSI [patch] (Claude)
- Place a zero-size child that starts at a StackPanel's end [patch] (Claude)
- Log a posted action's recoverable failure and run the rest [patch] (Claude)
- Run a re-posted action in the next pass, and request that pass [patch] (Claude)
- Measure a border's title in cells so a wide title fits its own width [patch] (Claude)
- Route no input through a border with no content area (Claude)
- Route input to an empty child the StackPanel placed (Claude)
- Skip collapsed StackPanel children during input routing ([@ImmortalWhiteIsBack](https://github.com/ImmortalWhiteIsBack))

